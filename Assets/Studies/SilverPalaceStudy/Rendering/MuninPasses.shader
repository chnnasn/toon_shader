Shader "SilverPalace/MuninPasses"
{
    Properties
    {
        _BaseMap("Depth coverage",2D)="white"{}
        _Width("Width in pixels",Range(0,3)) = 1
        _Ink("Ink",Color) = (.108,.068,.17,1)
        _Visible("Visible",Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+20" }
        Pass
        {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front ZWrite Off Offset 1, 1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Ink;
                float _Width, _Visible;
            CBUFFER_END
            float4 Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float4 p = TransformObjectToHClip(positionOS);
                float2 dir = TransformWorldToViewDir(TransformObjectToWorldNormal(normalOS)).xy;
                p.xy += dir * (_Width * 2 * p.w) / _ScaledScreenParams.xy;
                if (_Visible < .5) p = float4(2,2,2,1);
                return p;
            }
            half4 Frag() : SV_Target { return _Ink; }
            ENDHLSL
        }

        Pass
        {
            Name "FringeDepth"
            Tags { "LightMode"="MuninFringeDepth" }
            Cull Off ZWrite Off ZTest Always BlendOp Min Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4x4 _MuninProjection;
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings { float4 clip : SV_POSITION; float3 data : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 p = mul(_MuninProjection,float4(TransformObjectToWorld(positionOS),1)).xyz;
                o.clip = float4(p.xy,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.clip.y = -o.clip.y;
                #endif
                o.data = float3(uv,p.z);
                return o;
            }
            float Frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.data.xy).a - .39);
                return i.data.z;
            }
            ENDHLSL
        }
    }
}
