#!/usr/bin/env python3
"""Replace the AssetRipper placeholder DWC/UI/UGUI_* shaders with hand-written approximations.

Keeps each file's Properties block (so materials keep their values) and its .meta GUID; the
original placeholder is backed up once to Recovery/backups/ui_dummy_shaders. Shared code lives in
Assets/Shaders/GGT_UICommon.cginc. Re-run after editing the fragment bodies below."""
import pathlib, re, shutil

ROOT = pathlib.Path(__file__).resolve().parents[2]
SHADERS = ROOT / 'ExportedProject/Assets/Shaders'
BACKUP = ROOT / 'Recovery/backups/ui_dummy_shaders'
SKIP_UNIFORMS = {'_MainTex', '_StencilComp', '_Stencil', '_StencilOp', '_StencilWriteMask',
                 '_StencilReadMask', '_ColorMask', '_UseUIAlphaClip', '_texcoord'}

BASIC = r'''
    fixed4 t = ggt_main(i, UV);
    half4 c;
    #ifdef COLOURMODE_OVERLAY
    c.rgb = ggt_overlay(t.rgb, i.color.rgb); c.a = t.a * i.color.a;
    #else
    c = t * i.color;
    #endif
    #ifdef SUPPORT_GRAYSCALE
    c.rgb = ggt_gray(c.rgb, _GrayscaleAmount);
    #endif
'''

COMMON_FX = r'''
    fixed4 t = ggt_main(i, i.uv.xy);
    half4 c = t * i.color * _Color;
    float2 fxuv = i.uv.xy;
    #if defined(USE_ZW_AS_TEXCOORD_SCREEN)
    fxuv = ggt_screen_uv(i, 1);
    #elif defined(USE_TEXCOORD_ZW)
    fxuv = i.uv.zw;
    #endif
    #ifdef USE_POLARCOORDS
    float2 d = fxuv - 0.5;
    fxuv = float2(atan2(d.y, d.x) / 6.2831853 + 0.5, pow(saturate(length(d) * 2), POLARPOW));
    #endif
    half4 fxm = tex2D(_FXMap, i.uv.xy * _FXMap_ST.xy + _FXMap_ST.zw + _Time.y * _FXMapScrollParams.xy);
    fxuv = fxuv * _FXTexture_ST.xy + _FXTexture_ST.zw + _Time.y * _FXTextureScrollParams.xy
         + (fxm.rg - 0.5) * _FXMapScrollParams.z;
    half4 fx = tex2D(_FXTexture, fxuv);
    #ifdef USE_FXT_ALPHA
    c.rgb *= fx.rgb; c.a *= fx.a;
    #else
    c.rgb += fx.rgb * fx.a * c.a;
    #endif
'''

CUSTOM_MASTER = r'''
    float2 uv = i.uv.xy;
    #ifdef _SCROLL_MAINTEX
    uv += _Time.y * _ScrollMainParams.xy;
    #endif
    fixed4 t = ggt_main(i, uv);
    half4 vc = i.color * _Color;
    // _UIParamTexture: R = soft diagonal stripes, G = halftone/diamond pattern (screen space)
    #ifdef _SCREENUV_PARAMTEX
    float2 puv = ggt_screen_uv(i, _BackgroundFXParams.y);
    #else
    float2 puv = i.uv.xy * 4;
    #endif
    half4 p = tex2D(_UIParamTexture, puv * _UIParamTexture_ST.xy + _UIParamTexture_ST.zw);
    half3 fill = vc.rgb * lerp(1, p.r, 0.6);
    #ifdef _RED_AS_BACKGROUNDFX
    float wave = 0.5 + 0.5 * sin(_Time.y * _BackgroundFXParams.x * 6.2831853 + puv.y);
    fill = lerp(fill, saturate(fill * _BackgroundFXCol.rgb), saturate(p.g * (0.25 + 0.15 * wave)) * _BackgroundFXParams.w);
    #endif
    half4 c;
    #ifdef _TRICOLOR_ON
    // R = tinted fill (vertex colour / selectable tint), G and B = fixed tri-colours
    half3 col = fill;
    col = lerp(col, _TriColorG.rgb, t.g);
    col = lerp(col, _TriColorB.rgb, t.b);
    c = half4(col, t.a * vc.a);
    #else
    c = half4(t.rgb * fill, t.a * vc.a);
    #endif
    #ifdef _BLUE_AS_SHADOWMASK
    c.rgb *= 1 - 0.4 * t.b;
    #endif
    #ifdef _SEPERATEALPHAMAP_ON
    c.a *= tex2D(_AlphaMap, i.uv.xy).r;
    #endif
    #ifdef _PAPEROVERLAY_ON
    c.rgb *= lerp(1, tex2D(_PaperTexture, ggt_screen_uv(i, 2)).rgb, 0.5);
    #endif
    c.rgb = ggt_gray(c.rgb, _GrayscaleAmount);
'''

SCROLLER = r'''
    float2 uv = i.uv.xy;
    #ifdef _SCROLL_MAINTEX
    uv += _Time.y * _ScrollMainParams.xy;
    #endif
    fixed4 t = ggt_main(i, uv);
    half4 c = t * i.color * _Color;
    float2 oscale = any(_OverlayParams2.xy) ? _OverlayParams2.xy : float2(1, 1);
    half4 o = tex2D(_OverlayTexture, i.uv.xy * oscale + _Time.y * _OverlayParams1.xy);
    #ifdef LIGHTEN
    c.rgb = max(c.rgb, o.rgb * o.a * 0.5);
    #else
    c.rgb *= lerp(1, o.rgb, o.a * 0.5);
    #endif
    #ifdef _SEPERATEALPHAMAP_ON
    c.a *= tex2D(_AlphaMap, i.uv.xy).r;
    #endif
'''

PALETTE = r'''
    fixed4 t = ggt_main(i, i.uv.xy);
    half w = max(1, t.r + t.g + t.b);
    half3 pal = (t.r * _TriColorR.rgb + t.g * _TriColorG.rgb + t.b * _TriColorB.rgb) / w;
    half4 c;
    #ifdef COLOURMODE_OVERLAY
    c.rgb = ggt_overlay(pal, i.color.rgb);
    #else
    c.rgb = pal * i.color.rgb;
    #endif
    c.a = t.a * i.color.a;
'''

SCREEN_TRANSITION = r'''
    fixed4 t = ggt_main(i, i.uv.xy);
    half4 c = t * _Color;
    c.rgb *= i.color.rgb;
    #ifdef _TRANSMODE_RADIAL
    half m = saturate(length(i.uv.xy - 0.5) * 1.4142);
    #else
    half m = tex2D(_AlphaMap, i.uv.xy).r;
    #endif
    // vertex alpha drives the transition: 0 = hidden, 1 = fully covered
    half w = max(_TransWidth, 1e-3);
    c.a *= saturate((i.color.a * (1 + w) - m) / w);
'''

FRAGS = {
    'UGUI_Basic.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_BasicAdditive.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_SplashTransition.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_Map.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_MapOverlay.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_MapIcons.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_ColPick.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_LoadIndicator.shader': BASIC.replace('UV', 'i.uv.xy'),
    'UGUI_Pan.shader': BASIC.replace('UV', 'i.uv.xy + float2(_Time.y * _PanSpeed * 0.1, 0)'),
    'UGUI_GameModePan.shader': BASIC.replace('UV', 'i.uv.xy + _Time.y * _PanSpeedScale.xy + _PanPhaseXY.xy'),
    'UGUI_CloudPan.shader': BASIC.replace('UV', 'i.uv.xy + _Time.y * _PanSpeed.xy * 0.1'
                                          ' + (tex2D(_DistortTex, i.uv.xy + _Time.y * _PanSpeed.zw * 0.1).rg - 0.5) * _DistortAmountXY.xy'),
    'UGUI_CommonFX.shader': COMMON_FX.replace('POLARPOW', '1'),
    'UGUI_JailBreakBackground.shader': COMMON_FX.replace('POLARPOW', '_PolarPow'),
    'UGUI_CustomMaster.shader': CUSTOM_MASTER,
    'UGUI_FrontendScroller.shader': SCROLLER,
    'UGUI_FrontendScroller_Lighten.shader': '#define LIGHTEN\n' + SCROLLER,
    'UGUI_Palette.shader': PALETTE,
    'UGUI_ScreenTransition.shader': SCREEN_TRANSITION,
}
# Variables a body uses that some shaders do not declare as properties.
EXTRA_UNIFORMS = {'_Color': 'float4', '_GrayscaleAmount': 'float'}

def build(src, body, additive):
    name = re.search(r'Shader\s+"([^"]+)"', src).group(1)
    props = re.search(r'Properties\s*\{(.*?)\n\t\}', src, re.S).group(1)
    uniforms, keywords = [], []
    for line in props.splitlines():
        m = re.match(r'\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\("[^"]*",\s*([\w]+)', line)
        if not m:
            continue
        prop, kind = m.groups()
        for kw in re.findall(r'\[Toggle\((\w+)\)\]', line):
            keywords.append(kw)
        enum = re.search(r'\[KeywordEnum\(([^)]*)\)\]', line)
        if enum:
            opts = [o.strip().upper() for o in enum.group(1).split(',')]
            keywords.append(' '.join(f'{prop.upper()}_{o}' for o in opts))
        if prop in SKIP_UNIFORMS:
            continue
        if kind == '2D':
            uniforms += [f'sampler2D {prop};', f'float4 {prop}_ST;']
        elif kind in ('Vector', 'Color'):
            uniforms.append(f'float4 {prop};')
        else:
            uniforms.append(f'float {prop};')
    declared = ' '.join(uniforms)
    for var, typ in EXTRA_UNIFORMS.items():
        if var in body and f' {var};' not in ' ' + declared:
            body = body.replace('_Color', '1') if var == '_Color' else body.replace(var, '0')
    features = '\n'.join(f'            #pragma shader_feature_local {k}' for k in keywords
                         if k not in ('UNITY_UI_ALPHACLIP',))
    blend = 'Blend SrcAlpha One' if additive else 'Blend SrcAlpha OneMinusSrcAlpha'
    uni = '\n'.join('            ' + u for u in uniforms)
    frag = '\n'.join('            ' + l if l.strip() else '' for l in body.strip('\n').splitlines())
    return f'''Shader "{name}" {{
	Properties {{{props}
	}}
	// Hand-written approximation (original source not recoverable); see GGT_UICommon.cginc.
	SubShader {{
		Tags {{ "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }}
		Stencil {{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp]
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}}
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		{blend}
		ColorMask [_ColorMask]

		Pass {{
			CGPROGRAM
			#pragma vertex ggt_vert
			#pragma fragment frag
			#pragma target 3.0
			#pragma multi_compile_local _ UNITY_UI_CLIP_RECT
			#pragma multi_compile_local _ UNITY_UI_ALPHACLIP
{features}
			#include "GGT_UICommon.cginc"
{uni}

			fixed4 frag(ggt_v2f i) : SV_Target {{
{frag}
				return ggt_finish(i, c);
			}}
			ENDCG
		}}
	}}
	Fallback "UI/Default"
}}
'''

def main():
    BACKUP.mkdir(parents=True, exist_ok=True)
    for file, body in FRAGS.items():
        path = SHADERS / file
        backup = BACKUP / file
        if not backup.exists():
            shutil.copy(path, backup)
        src = backup.read_text()
        path.write_text(build(src, body, additive='Additive' in file))
        print('wrote', file)

if __name__ == '__main__':
    main()
