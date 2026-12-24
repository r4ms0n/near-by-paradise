// Mugre sobre la piel: se dibuja encima de la misma malla de la mano. «Offset» la adelanta un pelo para que no se pelee con la piel (eso
// eran los cortes), y la orilla se difumina en vez de recortarse. Conforme baja _Cutoff, la mancha crece.
Shader "Nbp/Mugre"
{
    Properties
    {
        _BaseMap ("Mugre (alfa = campo)", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Cutoff ("Corte", Range(0, 1.2)) = 1.01
        _Orilla ("Suavidad de la orilla", Range(0.01, 0.4)) = 0.14
        _Mojado ("Brillo", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Mugre"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff; half _Orilla; half _Mojado;
            CBUFFER_END
            struct Entra { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Sale { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; float3 mundo : TEXCOORD2; };
            Sale vert(Entra e)
            {
                Sale s;
                s.mundo = TransformObjectToWorld(e.pos.xyz);
                s.pos = TransformWorldToHClip(s.mundo);
                s.normal = TransformObjectToWorldNormal(e.normal);
                s.uv = e.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return s;
            }
            half4 frag(Sale s) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv);
                half hay = smoothstep(_Cutoff, _Cutoff + _Orilla, t.a);
                clip(hay - 0.01);
                half3 n = normalize(s.normal);
                Light luz = GetMainLight();
                half3 v = normalize(GetWorldSpaceViewDir(s.mundo));
                half3 alumbra = SampleSH(n) + luz.color * saturate(dot(n, luz.direction)) * 0.8;
                // al centro va más cargada; la orilla, más aguada
                half3 c = t.rgb * _BaseColor.rgb * lerp(1.15, 0.80, hay);
                half brillo = pow(saturate(dot(n, normalize(luz.direction + v))), 48) * _Mojado * hay;
                return half4(c * alumbra + brillo * luz.color, hay * 0.94);
            }
            ENDHLSL
        }
    }
}
