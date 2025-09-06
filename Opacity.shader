Shader "Custom/URP_OcularityFractional"
{
    Properties
    {
        // Replace BaseMap texture with a Color property
        _KeyColor ("Key Color", Color) = (1,1,1,1)
        
        // New property
            _RightEyeAlpha ("Right-Eye α", Range(0,1)) = 0.1

    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue"          = "Transparent"
            "RenderType"     = "Transparent"
        }
        LOD 100

        Pass
        {
            Name "UniversalUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Color property instead of textureW
            half4 _KeyColor;
            float _RightEyeAlpha;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

           half4 frag(Varyings IN) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

    half4 color = _KeyColor;

    // Left eye sees full alpha, right eye uses variable
    float a = (unity_StereoEyeIndex == 0) ? 1.0 : _RightEyeAlpha;
    color.a = a;

    return color;
}

            ENDHLSL
        }
    }
    FallBack "Universal Forward"
}
