Shader "Hidden/Element/Key Viewer Rain"
{
    Properties
    {
        [PerRendererData] _MainTex ("Key styles", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _ClipRect;
            half4 _Color;

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 tint : COLOR;
                float4 note : TEXCOORD0;  // local x,y and half extents
                float4 shape : TEXCOORD1; // radius, border, glow, border side
                float4 ramp : TEXCOORD2;  // gradient, far fade, near fade, feather
                half4 top : TEXCOORD3;
                half4 bottom : TEXCOORD4;
                half4 glowTop : TEXCOORD5;
                half4 glowBottom : TEXCOORD6;
                half4 border : TEXCOORD7;
                #ifdef UNITY_UI_CLIP_RECT
                float2 local : TEXCOORD8;
                #endif
            };

            // One row per binding. Read it at the four corners only.
            float4 style(float column, float row)
            {
                return tex2Dlod(_MainTex, float4((column + 0.5) / 7.0, abs(row), 0, 0));
            }

            Varyings vert(float4 position : POSITION, half4 color : COLOR, float4 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(position);
                o.tint = color * _Color;
                #ifdef UNITY_UI_CLIP_RECT
                o.local = position.xy;
                #endif
                o.top = style(0, uv.w);
                o.bottom = style(1, uv.w);
                o.glowTop = style(2, uv.w);
                o.glowBottom = style(3, uv.w);
                o.border = style(4, uv.w);
                o.shape = style(5, uv.w);
                float4 track = style(6, uv.w);
                float pad = max(track.w, o.shape.z);
                o.note = float4(uv.xy, max(abs(uv.xy) - pad, 0));
                o.shape.x = min(o.shape.x, min(o.note.z, o.note.w));
                float remaining = track.x - uv.z;
                o.ramp = float4(remaining / track.x, track.y > 0 ? remaining / track.y : 1,
                    track.z > 0 ? uv.z / track.z : 1, uv.w < 0 ? -track.w : track.w);
                return o;
            }

            float coverage(float distance, float aa)
            {
                return aa > 0 ? saturate(1 - distance / max(aa, 1e-6)) : step(distance, 0);
            }

            // Include only one edge when both fall exactly on pixel centers.
            float span(float x, float extent)
            {
                float w = max(extent, 0);
                return step(-w, x) - step(w, x);
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Signed distance to the rounded body in the note's own axes.
                float2 edge = abs(i.note.xy) - i.note.zw;
                float2 q = edge + i.shape.x;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - i.shape.x;
                float aa = abs(i.ramp.w);
                float outer = coverage(d, aa);
                float inner = outer;
                if (i.shape.y > 0)
                {
                    float side = i.shape.w < 1.5 ? edge.x : edge.y;
                    inner = i.shape.w < 0.5 ? coverage(d + i.shape.y, aa)
                        : outer * coverage(side + i.shape.y, aa);
                }
                // Only the outward feather crosses a straight side. Clip it even at
                // the tangent so a soft corner never protrudes past the hard edge.
                // Local x runs across the track, including horizontal or reversed rain.
                if (i.ramp.w <= 0)
                {
                    float across = i.shape.w < 1.5 ? i.shape.y : 0;
                    outer *= span(i.note.x, i.note.z);
                    inner *= span(i.note.x, i.note.z - across);
                }

                half ratio = saturate(i.ramp.x);
                half4 body = lerp(i.top, i.bottom, ratio);
                half4 glow = lerp(i.glowTop, i.glowBottom, ratio);
                half falloff = i.shape.z > 0 ? saturate(1 - max(d, 0) / i.shape.z) : 0;
                half fade = saturate(min(i.ramp.y, i.ramp.z));
                half bodyAlpha = body.a * inner * fade;
                half edgeAlpha = i.border.a * (outer - inner) * fade;
                half glowAlpha = glow.a * body.a * falloff * falloff * fade;
                half alpha = saturate(bodyAlpha + edgeAlpha + glowAlpha);
                half3 rgb = body.rgb * bodyAlpha + i.border.rgb * edgeAlpha + glow.rgb * glowAlpha;

                half opacity = i.tint.a;
                #ifdef UNITY_UI_CLIP_RECT
                opacity *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha * opacity - 0.001);
                #endif
                return half4(min(rgb, alpha) * i.tint.rgb, alpha) * opacity;
            }
            ENDCG
        }
    }
}
