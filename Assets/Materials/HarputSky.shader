Shader "Harput/Night Sky"
{
    Properties { _Dawn ("Dawn", Range(0,1)) = 0  _Alarm ("Alarm", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Dawn;
            float _Alarm;
            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings vert(float4 p : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(p.xyz);
                o.ray = p.xyz;
                return o;
            }
            float hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
                v += dot(v,v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float noise(float2 p)
            {
                float2 f=frac(p);
                f=f*f*(3-2*f);
                float2 i=floor(p);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                            lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 dir=normalize(input.ray);
                float up=saturate(dir.y);
                float3 sky=lerp(float3(.005,.012,.048),float3(.18,.265,.42),exp(-5.5*up));
                float2 uv=dir.xz/(.3+up)*4 + _Time.y*.003;
                float cloud=noise(uv)*.55+noise(uv*2.4)*.28+noise(uv*6)*.17;
                sky += smoothstep(.45,.86,cloud)*float3(.054,.07,.094);
                float2 cell=dir.xz/(1+up)*145;
                float star=hash(floor(cell));
                sky += smoothstep(.965,1,star)*(1-smoothstep(.02,.16,length(frac(cell)-.5)))*smoothstep(.04,.38,up);
                float d=distance(dir,normalize(float3(-.48,.40,1)));
                sky += float3(.5,.72,1)*(.45*exp(-8*d)+.6*exp(-25*d));
                sky += (1-smoothstep(.051,.054,d))*float3(2.6,3,3.1);
                float3 sunrise = lerp(float3(.14,.22,.43),float3(1.45,.36,.09),exp(-4.4*up));
                sunrise += smoothstep(.38,.9,cloud)*float3(.45,.21,.13);
                float sun = distance(dir,normalize(float3(.28,lerp(-.26,.13,_Dawn),1)));
                sunrise += float3(1,.55,.18)*(2*exp(-7*sun)+5*(1-smoothstep(.047,.052,sun)));
                float3 col = lerp(sky, sunrise, _Dawn);
                float3 alarmCol = lerp(col * float3(1.15, 0.42, 0.30), float3(1.25, 0.22, 0.08), exp(-3.5 * up));
                alarmCol += smoothstep(.35, .85, cloud) * float3(.55, .14, .06);
                return half4(lerp(col, alarmCol, _Alarm * 0.78), 1);
            }
            ENDHLSL
        }
    }
}
