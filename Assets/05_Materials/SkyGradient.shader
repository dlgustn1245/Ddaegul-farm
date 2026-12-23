// 하늘. 지평선에서 위로 색이 바뀌고, 밤에는 별과 달이 뜬다. 색은 DayCycle이 시각에 맞춰 넣는다.
Shader "Ddaegul/SkyGradient"
{
    Properties
    {
        _Top ("위", Color) = (0.36, 0.66, 0.85, 1)
        _Middle ("가운데", Color) = (0.68, 0.86, 0.9, 1)
        _Horizon ("지평선", Color) = (0.98, 0.93, 0.8, 1)
        _Night ("밤", Range(0, 1)) = 0
        _Moon ("달 방향", Vector) = (-0.12, 0.074, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top, _Middle, _Horizon;
            float4 _Moon;
            float _Night;
            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex.xyz);
                o.dir = vertex.xyz;
                return o;
            }
            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                // 카메라에는 지평선 위 약 7도까지만 보여서 색을 그 안에 모은다
                float h = saturate(d.y / 0.14);
                half3 color = h < 0.45 ? lerp(_Horizon, _Middle, smoothstep(0, 1, h / 0.45)).rgb : lerp(_Middle, _Top, (h - 0.45) / 0.55).rgb;

                float2 uv = float2(atan2(d.x, d.z), d.y) * 130;
                float2 cell = floor(uv);
                float pick = Hash(cell);
                float2 center = 0.3 + 0.4 * float2(Hash(cell + 3.7), Hash(cell + 9.1));
                float star = step(0.9, pick) * smoothstep(0.22, 0, length(frac(uv) - center));
                star *= 0.6 + 0.4 * sin(_Time.y * (1 + frac(pick * 91) * 2) + pick * 300);
                color += star * _Night * 2.5 * smoothstep(0.1, 0.5, h);

                float moon = dot(d, normalize(_Moon.xyz));
                color += half3(1, 0.95, 0.8) * _Night * (smoothstep(0.99972, 0.99978, moon) * 1.6 + pow(saturate(moon), 900) * 0.35);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
