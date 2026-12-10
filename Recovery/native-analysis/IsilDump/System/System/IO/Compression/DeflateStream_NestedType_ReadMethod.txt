Type: System.IO.Compression.DeflateStream+ReadMethod

Method: System.Void .ctor(System.Object object, System.IntPtr method)

Disassembly:
	sub rsp,28h
	cmp dword ptr [184F26B80h],0
	mov r11,rdx
	mov rax,[r8+8]
	mov r9,rcx
	mov [rcx+10h],rax
	mov [rcx+28h],r8
	mov [rcx+20h],rdx
	je short 00000001829C8FE1h
	lea r10,[rcx+20h]
	shr r10,0Ch
	lea rcx,[184F85C40h]
	and r10d,1FFFFFh
	mov eax,r10d
	shr rax,6
	and r10d,3Fh
	lea rdx,[rcx+rax*8]
	prefetchw [rdx]
	nop dword ptr [rax+rax]
	mov rax,[rdx]
	mov rcx,rax
	bts rcx,r10
	lock cmpxchg [rdx],rcx
	jne short 00000001829C8FD0h
	movzx eax,byte ptr [r8+52h]
	mov [r9+40h],r9
	test byte ptr [r8+4Ch],10h
	je short 00000001829C9010h
	cmp al,3
	jne short 00000001829C9034h
	lea rax,[180096EF0h]
	mov [r9+18h],rax
	lea rax,[180096E20h]
	mov [r9+38h],rax
	add rsp,28h
	ret
	cmp al,2
	jne short 00000001829C902Fh
	lea rax,[180096EB0h]
	mov [r9+18h],rax
	lea rax,[180096E20h]
	mov [r9+38h],rax
	add rsp,28h
	ret
	test r11,r11
	je short 00000001829C9054h
	mov rax,[r9+20h]
	mov [r9+40h],rax
	mov rax,[r9+10h]
	mov [r9+18h],rax
	lea rax,[180096E20h]
	mov [r9+38h],rax
	add rsp,28h
	ret
	lea rdx,[183CB62E0h]
	xor ecx,ecx
	call 00000001804BA9E0h
	mov rcx,rax
	xor edx,edx
	call 00000001804BA980h

ISIL:
	001 ShiftStack -40
	002 Compare [0x184F26B80], 0
	003 Move r11, rdx
	004 Move rax, [r8+8]
	005 Move r9, rcx
	006 Move [rcx+16], rax
	007 Move [rcx+40], r8
	008 Move [rcx+32], rdx
	009 JumpIfEqual {30}
	010 LoadAddress r10, [rcx+32]
	011 ShiftRight r10, 12
	012 LoadAddress rcx, [0x184F85C40]
	013 And r10, r10, 0x1FFFFF
	014 Move rax, r10
	015 ShiftRight rax, 6
	016 And r10, r10, 63
	017 LoadAddress rdx, [rcx+rax*8]
	018 Nop 
	019 Nop 
	020 Move rax, [rdx]
	021 Move rcx, rax
	022 NotImplemented "bts rcx,r10"
	023 Compare rax, [rdx]
	024 JumpIfNotEqual {27}
	025 Move [rdx], rcx
	026 Goto {28}
	027 Move rax, [rdx]
	028 Nop 
	029 JumpIfNotEqual {20}
	030 Move rax, [r8+82]
	031 Move [r9+64], r9
	032 Compare [r8+76], 16
	033 JumpIfEqual {42}
	034 Compare rax, 3
	035 JumpIfNotEqual {52}
	036 LoadAddress rax, [0x180096EF0]
	037 Move [r9+24], rax
	038 LoadAddress rax, [0x180096E20]
	039 Move [r9+56], rax
	040 ShiftStack 40
	041 Return 
	042 Compare rax, 2
	043 JumpIfNotEqual {50}
	044 LoadAddress rax, [0x180096EB0]
	045 Move [r9+24], rax
	046 LoadAddress rax, [0x180096E20]
	047 Move [r9+56], rax
	048 ShiftStack 40
	049 Return 
	050 Compare r11, 0
	051 JumpIfEqual {60}
	052 Move rax, [r9+32]
	053 Move [r9+64], rax
	054 Move rax, [r9+16]
	055 Move [r9+24], rax
	056 LoadAddress rax, [0x180096E20]
	057 Move [r9+56], rax
	058 ShiftStack 40
	059 Return 
	060 LoadAddress rdx, [0x183CB62E0]
	061 Move rcx, 0
	062 Call 0x1804BA9E0, rcx, rdx, r8, r9
	063 Move rcx, rax
	064 Move rdx, 0
	065 Call 0x1804BA980, rcx, rdx, r8, r9

Method: System.Int32 Invoke(System.Byte[] array, System.Int32 offset, System.Int32 count)

Disassembly:
	mov rax,[rcx+28h]
	mov r10,[rcx+18h]
	mov rcx,[rcx+40h]
	mov [rsp+28h],rax
	jmp r10

ISIL:
	001 Move rax, [rcx+40]
	002 Move r10, [rcx+24]
	003 Move rcx, [rcx+64]
	004 Move stack:0x28, rax
	005 CallNoReturn r10

Method: System.IAsyncResult BeginInvoke(System.Byte[] array, System.Int32 offset, System.Int32 count, System.AsyncCallback callback, System.Object object)

Disassembly:
	mov [rsp+20h],r9d
	mov [rsp+18h],r8d
	push rbx
	sub rsp,40h
	mov rbx,rcx
	mov [rsp+20h],rdx
	mov rcx,[184F250B8h]
	lea rdx,[rsp+60h]
	mov qword ptr [rsp+38h],0
	call 000000018050BE70h
	mov rcx,[184F250B8h]
	lea rdx,[rsp+68h]
	mov [rsp+28h],rax
	call 000000018050BE70h
	mov r9,[rsp+78h]
	lea rdx,[rsp+20h]
	mov r8,[rsp+70h]
	mov rcx,rbx
	mov [rsp+30h],rax
	call 00000001804BA360h
	add rsp,40h
	pop rbx
	ret

ISIL:
	001 Move stack:0x20, r9
	002 Move stack:0x18, r8
	003 ShiftStack -8
	004 Move stack:0x0, rbx
	005 ShiftStack -64
	006 Move rbx, rcx
	007 Move stack:0x20, rdx
	008 Move rcx, [0x184F250B8]
	009 LoadAddress rdx, stack:0x60
	010 Move stack:0x38, 0
	011 Call "il2cpp_vm_object_box", rcx, rdx, r8, r9
	012 Move rcx, [0x184F250B8]
	013 LoadAddress rdx, stack:0x68
	014 Move stack:0x28, rax
	015 Call "il2cpp_vm_object_box", rcx, rdx, r8, r9
	016 Move r9, stack:0x78
	017 LoadAddress rdx, stack:0x20
	018 Move r8, stack:0x70
	019 Move rcx, rbx
	020 Move stack:0x30, rax
	021 Call 0x1804BA360, rcx, rdx, r8, r9
	022 ShiftStack 64
	023 Move rbx, stack:0x0
	024 ShiftStack 8
	025 Return rax

Method: System.Int32 EndInvoke(System.IAsyncResult result)

Disassembly:
	sub rsp,38h
	mov rcx,rdx
	lea r8,[rsp+58h]
	lea rdx,[rsp+20h]
	call 00000001804EBC80h
	mov rcx,[rsp+58h]
	test rcx,rcx
	jne short 0000000180D2A223h
	test rax,rax
	je short 0000000180D2A21Dh
	mov eax,[rax+10h]
	add rsp,38h
	ret
	call 00000001804BA9C0h
	int 3
	call 0000000180526560h

ISIL:
	001 ShiftStack -56
	002 Move rcx, rdx
	003 LoadAddress r8, stack:0x58
	004 LoadAddress rdx, stack:0x20
	005 Call 0x1804EBC80, rcx, rdx, r8, r9
	006 Move rcx, stack:0x58
	007 Compare rcx, 0
	008 JumpIfNotEqual {16}
	009 Compare rax, 0
	010 JumpIfEqual {14}
	011 Move rax, [rax+16]
	012 ShiftStack 56
	013 Return rax
	014 Call 0x1804BA9C0, rcx, rdx, r8, r9
	015 Interrupt 
	016 Call "il2cpp_raise_exception", rcx, rdx, r8, r9

