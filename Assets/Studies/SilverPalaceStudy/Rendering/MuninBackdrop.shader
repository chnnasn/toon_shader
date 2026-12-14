Shader "SilverPalace/Studio"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = float4(positionOS.xy * 2, .5, 1);
                o.uv = positionOS.xy * float2(1,_ProjectionParams.x);
                return o;
            }
            float Hash(float2 p)
            {
                float3 a = frac(float3(p.xyx) * float3(.1031,.1030,.0973));
                a += dot(a,a.yzx + 33.33);
                return frac((a.x+a.y)*a.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
                            lerp(Hash(cell+float2(0,1)),Hash(cell+1),f.x),f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * float2(_ScreenParams.x / _ScreenParams.y,1);
                float h = .5 - p.y;
                float full = smoothstep(6,8,-_WorldSpaceCameraPos.z);
                float horizon = lerp(.64,.612,full);
                float bank = lerp(.94,.756,full);
                float2 halo = (p - float2(-.04,.17)) * float2(6,4);
                float3 sky = float3(.0011,.0013,.0023) + float3(.012,.007,.009) * exp(-dot(halo,halo));
                sky += float3(.018,.023,.047) * pow(saturate((h-.08)/(horizon-.08)),2.8);
                float2 star = p * 7.5;
                float2 cell = floor(star);
                float2 local = frac(star) - .16 - .68 * float2(Hash(cell+1),Hash(cell+4));
                float d = abs(local.x+.4*local.y) + abs(local.y-.3*local.x);
                float fleck = step(.69,Hash(cell)) * (1-smoothstep(.007,.033,d));
                sky += float3(1,.55,.085) * fleck * (1-smoothstep(.21,.58,h));

                float waterline = saturate((h-horizon)/(bank-horizon));
                float2 waterUV = p * float2(32,520);
                float ripples = Noise(waterUV) * .63 + Noise(waterUV*float2(2.43,2.13)) * .37;
                float3 water = lerp(float3(.009,.011,.025),float3(.048,.061,.123),waterline);
                water += float3(.06,.07,.115) * (ripples-.42) * waterline;
                float glimmer = pow(ripples,5) * exp(-p.x*p.x*18);
                water += float3(.25,.2,.17) * glimmer;
                float coast = bank + .008 * (Noise(p*float2(24,180))-.5);
                float2 stone = p * float2(6,23);
                float grain = Hash(floor(i.positionCS.xy));
                float cloud = Noise(stone) + .44*Noise(stone*3) + .28*Noise(stone*9);
                float road = smoothstep(-.002,.002,p.x*.22 + h - .90);
                float3 floorColor = lerp(float3(.172,.184,.29),float3(.39,.37,.38),road);
                floorColor *= .68 + .36*cloud + .26*(grain-.5);
                floorColor += .18 * saturate((h-.8)*5);
                floorColor += step(.998,grain)*float3(.5,.31,.07);
                float2 contact = (p-float2(0,-.45))*float2(11,76);
                float2 cast = float2((p.x-.091)*4.8,(p.y+.445-p.x*.17)*37);
                floorColor *= 1 - full * min(.85,.65*exp(-dot(contact,contact))+.48*exp(-dot(cast,cast)));
                float3 result = lerp(sky,water,smoothstep(horizon-.001,horizon+.001,h));
                result = lerp(result,floorColor,smoothstep(coast-.006,coast+.006,h));
                return half4(result * (1-.36*smoothstep(.26,.83,abs(p.x))),1);
            }
            ENDHLSL
        }
    }
}
