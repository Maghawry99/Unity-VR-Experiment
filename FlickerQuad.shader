Shader "Hidden/SGDCue_Overlay_Luminance"
{
    Properties
    {
        _Freq        ("Frequency (Hz)",    Float) = 10.0
        _Intensity   ("Intensity (i)",     Range(0,1)) = 0.095
        _DutyCycle   ("Duty Cycle",        Range(0,1)) = 0.5
        _Sigma       ("Gaussian σ (norm)", Float) = 0.37
        _RadiusUV    ("Radius (UV)",       Float) = 0.5   // half‐quad in UV space
    }
    SubShader
    {
        // Draw last, on top of everything
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            float _Freq;
            float _Intensity;
            float _DutyCycle;
            float _Sigma;
            float _RadiusUV;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 screenPos  : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS);
                OUT.uv         = IN.uv;
                OUT.screenPos  = ComputeScreenPos(OUT.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 1) Compute base screen UV
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                screenUV = screenUV * 0.5 + 0.5;
                screenUV = saturate(screenUV);

             
          

                // 3) Sample scene
                float4 sceneCol = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, screenUV);

                // 4) Circle test in UV-space
                float2 delta = IN.uv - 0.5;
                float rUV = length(delta);
                if (rUV > _RadiusUV) discard;

                // 5) Gaussian mask
                float mask = exp(-0.5 * (rUV * rUV) / (_Sigma * _Sigma));

                // 6) 10 Hz white/black flicker
                float phase   = frac(_Time.y * _Freq);
                bool  isWhite = phase < _DutyCycle;
                float4 target = isWhite ? float4(1,1,1, sceneCol.a)
                                         : float4(0,0,0, sceneCol.a);

                // 7) Mix by intensity
                float4 mixed = lerp(sceneCol, target, _Intensity);

                // 8) Final blend & alpha
                float3 outRGB = mixed.rgb * mask + sceneCol.rgb * (1 - mask);
                float  outA   = mask * _Intensity;
                return float4(outRGB, outA);
            }
            ENDHLSL
        }
    }
}
