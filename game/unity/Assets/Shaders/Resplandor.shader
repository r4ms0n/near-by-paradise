// Luz pintada: un disco que se suma a lo que hay atrás y se apaga hacia la orilla. Para el charco de luz de los faroles y su halo.
Shader "Nbp/Resplandor"
{
    Properties { _Color ("Color", Color) = (1, 0.82, 0.48, 1) _Fuerza ("Fuerza", Float) = 0.5 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One ZWrite Off Cull Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Fuerza; CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (A a) { V o; o.p = TransformObjectToHClip(a.p.xyz); o.uv = a.uv * 2 - 1; return o; }
            half4 frag (V i) : SV_Target { half d = saturate(1 - length(i.uv)); return half4(_Color.rgb * (_Fuerza * d * d * (3 - 2 * d)), 1); }
            ENDHLSL
        }
    }
}
