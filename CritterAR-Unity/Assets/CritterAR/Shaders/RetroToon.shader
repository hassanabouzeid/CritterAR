// CritterAR - retro cartoon shader (built-in render pipeline).
//
// 1970s anime / cel look: flat two-tone lighting with a crisp highlight and a soft rim, plus an
// ink outline drawn as an inverted hull of constant pixel width. Receives and casts shadows.
// Used by the Retro_* materials that the setup script creates.

Shader "CritterAR/RetroToon"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Texture (optional)", 2D) = "white" {}
        _ShadeStrength ("Shade brightness", Range(0, 1)) = 0.62
        _RampThreshold ("Light/shade threshold", Range(-1, 1)) = 0.12
        _RampSmooth ("Light/shade softness", Range(0.001, 0.3)) = 0.03
        _SpecSize ("Highlight size", Range(0.5, 1)) = 0.93
        _SpecStrength ("Highlight strength", Range(0, 1)) = 0.35
        _RimStrength ("Rim strength", Range(0, 1)) = 0.2
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _OutlineColor ("Outline color", Color) = (0.04, 0.04, 0.06, 1)
        _OutlineWidth ("Outline width (pixels)", Range(0, 8)) = 2.4
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            fixed4 _Color; half _ShadeStrength, _RampThreshold, _RampSmooth;
            half _SpecSize, _SpecStrength, _RimStrength;
            half4 _EmissionColor;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float3 v = normalize(_WorldSpaceCameraPos - i.worldPos);
                half atten = SHADOW_ATTENUATION(i);

                half ndl = dot(n, l);
                half lit = smoothstep(_RampThreshold - _RampSmooth, _RampThreshold + _RampSmooth, ndl) * atten;

                fixed3 albedo = _Color.rgb * tex2D(_MainTex, i.uv).rgb;
                half3 lightCol = saturate(_LightColor0.rgb);
                half3 ambient = ShadeSH9(half4(n, 1));
                half3 col = albedo * (lerp(_ShadeStrength, 1.0, lit) * lightCol + ambient * 0.25);

                // Crisp cartoon highlight and a soft rim on the lit side.
                half3 h = normalize(l + v);
                col += step(_SpecSize, dot(n, h)) * lit * _SpecStrength * lightCol;
                half rim = smoothstep(0.62, 0.78, 1.0 - saturate(dot(n, v)));
                col += rim * _RimStrength * lit * lightCol;

                col += _EmissionColor.rgb;
                return fixed4(col, 1);
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode" = "Always" }
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor; float _OutlineWidth;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Push the back faces out along the screen-space normal by a constant number of pixels.
                float3 viewNormal = mul((float3x3)UNITY_MATRIX_IT_MV, v.normal);
                float2 dir = TransformViewToProjection(viewNormal.xy);
                float len = max(length(dir), 1e-5);
                o.pos.xy += (dir / len) * _OutlineWidth * 2.0 / _ScreenParams.xy * o.pos.w;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target { return _OutlineColor; }
            ENDCG
        }
    }
    FallBack "Legacy Shaders/VertexLit"   // provides the shadow caster pass
}
