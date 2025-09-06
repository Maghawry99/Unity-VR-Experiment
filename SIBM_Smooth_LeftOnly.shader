// Assets/Shaders/SIBM_Smooth_LeftOnly.shader
Shader "Custom/SIBM_Smooth_LeftOnly"
{
    Properties
    {
        _Radius       ("Inner Radius (UV)",   Float) = 0.5
        _FalloffWidth ("Edge Falloff Width",  Float) = 0.02
        _Strength     ("Intensity (0–1)",     Float) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Radius, _FalloffWidth, _Strength;

            struct v2f {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.texcoord;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // only left eye
                if (unity_StereoEyeIndex != 0) 
                    discard;

                float2 d = i.uv - 0.5;
                float dist = length(d);
                if (dist > _Radius + _FalloffWidth)
                    discard;

                // smooth circular mask
                float m = smoothstep(_Radius + _FalloffWidth, _Radius, dist);
                // additive brighten
                return fixed4(_Strength * m, _Strength * m, _Strength * m, 1);
            }
            ENDHLSL
        }
    }
}
