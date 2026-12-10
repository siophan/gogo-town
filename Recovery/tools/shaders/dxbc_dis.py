#!/usr/bin/env python3
# Minimal DXBC (SM4/5 SHDR/SHEX) disassembler: enough to read Unity-compiled shaders. usage: dxbc_dis.py file.dxbc
import struct, sys
OPS = """add and break breakc call callc case continue continuec cut default deriv_rtx deriv_rty discard div dp2 dp3 dp4 else emit
emitthencut endif endloop endswitch eq exp frc ftoi ftou ge iadd if ieq ige ilt imad imax imin imul ine ineg ishl ishr itof label ld
ld_ms log loop lt mad min max customdata mov movc mul ne nop not or resinfo ret retc round_ne round_ni round_pi round_z rsq sample
sample_c sample_c_lz sample_l sample_d sample_b sqrt switch sincos udiv ult uge umul umad umax umin ushr utof xor dcl_resource
dcl_constantbuffer dcl_sampler dcl_indexrange dcl_gs_output_topology dcl_gs_input_primitive dcl_maxout dcl_input dcl_input_sgv
dcl_input_siv dcl_input_ps dcl_input_ps_sgv dcl_input_ps_siv dcl_output dcl_output_sgv dcl_output_siv dcl_temps dcl_indexable_temp
dcl_globalflags reserved0 lod gather4 sample_pos sample_info reserved1 hs_decls hs_control_point_phase hs_fork_phase hs_join_phase
emit_stream cut_stream emitthencut_stream interface_call bufinfo deriv_rtx_coarse deriv_rtx_fine deriv_rty_coarse deriv_rty_fine
gather4_c gather4_po gather4_po_c rcp f32tof16 f16tof32 uaddc usubb countbits firstbit_hi firstbit_lo firstbit_shi ubfe ibfe bfi
bfrev swapc dcl_stream dcl_function_body dcl_function_table dcl_interface dcl_input_cp_count dcl_output_cp_count dcl_tess_domain
dcl_tess_partitioning dcl_tess_output_primitive dcl_hs_max_tessfactor dcl_hs_fork_instance_count dcl_hs_join_instance_count
dcl_thread_group dcl_uav_typed dcl_uav_raw dcl_uav_structured dcl_tgsm_raw dcl_tgsm_structured dcl_resource_raw
dcl_resource_structured ld_uav_typed store_uav_typed ld_raw store_raw ld_structured store_structured""".split()
OT = {0:"r",1:"v",2:"o",3:"x",4:"l",5:"d",6:"s",7:"t",8:"cb",9:"icb",10:"label",11:"vPrim",12:"oDepth",13:"null",14:"rasterizer",
      15:"oMask",16:"stream",17:"fb",18:"ft",19:"iface",20:"fp",21:"vocp",22:"vicp",23:"vpc",24:"oForkInst",25:"oCP",26:"vForkInst",
      27:"vJoinInst",28:"vDomain",29:"this",30:"u",31:"g",32:"vThreadID",33:"vThreadGroupID",34:"vThreadIDInGroup",35:"vCoverage",
      36:"vThreadIDInGroupFlattened",37:"vGSInstanceID",38:"oDepthGE",39:"oDepthLE",40:"vCycleCounter"}
C = "xyzw"
def fnum(u):
    f = struct.unpack("<f", struct.pack("<I", u))[0]
    if u == 0: return "0"
    if 0 < u < 0x10000 or u >= 0xffff0000: return "%d" % (u if u < 0x80000000 else u - (1 << 32))
    return ("%.6g" % f)
class R:
    def __init__(s, w): s.w = w; s.i = 0
    def n(s): v = s.w[s.i]; s.i += 1; return v
def operand(r):
    t = r.n(); nc = t & 3; typ = (t >> 12) & 0xff; dim = (t >> 20) & 3
    mod = ""
    ext = t >> 31
    while ext:
        e = r.n(); ext = e >> 31
        if (e & 0x3f) == 1: mod = {0:"",1:"-",2:"abs",3:"-abs"}[(e >> 6) & 0xff if ((e >> 6) & 0xff) < 4 else 0]
    sw = ""
    if nc == 2:
        m = (t >> 2) & 3
        if m == 0:
            k = (t >> 4) & 0xf; sw = "." + "".join(C[i] for i in range(4) if k >> i & 1) if k else ""
        elif m == 1:
            k = (t >> 4) & 0xff; sw = "." + "".join(C[(k >> (2 * i)) & 3] for i in range(4))
        else: sw = "." + C[(t >> 4) & 3]
    if typ == 4:
        vals = [r.n() for _ in range(4 if nc == 2 else 1)]
        return "l(" + ", ".join(fnum(v) for v in vals) + ")"
    if typ == 5:
        vals = [struct.unpack("<d", struct.pack("<II", r.n(), r.n()))[0] for _ in range(4 if nc == 2 else 1)]
        return "d(" + ", ".join("%g" % v for v in vals) + ")"
    idx = []
    for i in range(dim):
        rep = (t >> (22 + 3 * i)) & 7
        if rep == 0: idx.append(str(r.n()))
        elif rep == 1: lo = r.n(); hi = r.n(); idx.append(str(lo | hi << 32))
        elif rep == 2: idx.append(operand(r))
        elif rep == 3: a = r.n(); idx.append("%s + %d" % (operand(r), a))
        elif rep == 4: lo = r.n(); r.n(); idx.append("%s + %d" % (operand(r), lo))
    name = OT.get(typ, "op%d" % typ)
    if name in ("cb", "icb", "x") or dim > 1:
        s = name + (idx[0] if idx and name != "icb" else "") + "".join("[%s]" % i for i in (idx[1:] if name != "icb" else idx))
    else:
        s = name + "".join(idx[:1]) + "".join("[%s]" % i for i in idx[1:])
    s += sw
    if mod == "-": s = "-" + s
    elif mod == "abs": s = "|%s|" % s
    elif mod == "-abs": s = "-|%s|" % s
    return s
def sig(data, title):
    cnt, _ = struct.unpack_from("<II", data, 0)
    step = 24
    for i in range(cnt):
        no, si, sv, ct, reg, mask, rw = struct.unpack_from("<IIIIIBB", data, 8 + step * i)
        name = data[no:data.index(b"\0", no)].decode()
        print("// %s %s%d reg=%d mask=%s sv=%d" % (title, name, si, reg, "".join(C[j] for j in range(4) if mask >> j & 1), sv))
def main(fn):
    b = open(fn, "rb").read()
    assert b[:4] == b"DXBC"
    n = struct.unpack_from("<I", b, 28)[0]
    for off in struct.unpack_from("<%dI" % n, b, 32):
        cc = b[off:off + 4]; sz = struct.unpack_from("<I", b, off + 4)[0]; d = b[off + 8:off + 8 + sz]
        if cc == b"ISGN": sig(d, "in ")
        elif cc == b"OSGN": sig(d, "out")
        elif cc in (b"SHDR", b"SHEX"):
            w = struct.unpack("<%dI" % (len(d) // 4), d)
            print("// version %x, %d dwords" % (w[0], w[1]))
            i = 2; indent = 0
            while i < len(w):
                t = w[i]; op = t & 0x7ff; name = OPS[op] if op < len(OPS) else "op%d" % op
                if op == 53:
                    ln = w[i + 1]
                    if (t >> 11) == 3:
                        vals = w[i + 2:i + ln]
                        print("  dcl_immediateConstantBuffer {")
                        for k in range(0, len(vals), 4): print("    { " + ", ".join(fnum(v) for v in vals[k:k + 4]) + " }")
                        print("  }")
                    i += ln; continue
                ln = (t >> 24) & 0x7f
                r = R(w[i + 1:i + ln])
                ext = t >> 31; extra = ""
                while ext:
                    e = r.n(); ext = e >> 31
                    if (e & 0x3f) == 1: extra += " aoffimmi(%d,%d,%d)" % tuple(((e >> s & 0xf) ^ 8) - 8 for s in (9, 13, 17))
                ops = []
                if op in (104,): ops = [str(r.n())]
                elif op == 105: ops = ["x%d[%d], %d" % (r.n(), r.n(), r.n())]
                elif op == 106: ops = ["flags=%x" % (t >> 11 & 0x1fff)]
                else:
                    try:
                        while r.i < len(r.w):
                            if op in (88, 96, 97, 99, 100, 102, 103, 161, 162, 156, 158) and ops:
                                ops.append("0x%x" % r.n()); continue
                            ops.append(operand(r))
                    except Exception as ex: ops.append("<%s>" % ex)
                if op in (18, 21, 22, 23): indent = max(0, indent - 1)
                sat = "_sat" if (t >> 13 & 1) and op < 88 and op not in (31, 3, 13, 8, 63, 5) else ""
                tst = ("_nz" if t >> 18 & 1 else "_z") if op in (31, 3, 13, 8, 63, 5) else ""
                if op == 61: tst = "_" + ["float", "rcpFloat", "uint"][t >> 11 & 3]
                if op == 98: extra += " interp=%d" % (t >> 11 & 0xf)
                print("  " + "  " * indent + name + sat + tst + extra + " " + ", ".join(ops))
                if op in (31, 18, 48, 76): indent += 1
                i += ln
main(sys.argv[1])
