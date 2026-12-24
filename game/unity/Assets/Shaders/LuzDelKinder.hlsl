#ifndef NBP_LUZ_DEL_KINDER
#define NBP_LUZ_DEL_KINDER

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Las pone Apagador en las piezas de un cuarto a oscuras. Con la lámpara prendida, _Apagon vale 0 y no cuesta nada.
TEXTURE2D(_MapaVentana);                 // lo que entra por las ventanas, con sus sombras
TEXTURE2D(_MapaVecino);                  // lo que llega del cuarto de junto por un cristal o por arriba del muro
// La luz ambiente al aire libre (CicloDiaNoche), esté donde esté la maestra.
half4 _AfueraCielo, _AfueraMedio, _AfueraPiso;

#define NBP_ESCALA_MAPA 2.0              // los mapas van de 0 a 2 y guardan la raíz: así lo oscuro no se ve a franjas

void LuzDelKinder(GIParams p, out URP_LIGHT_ACCUM3 gi, out half4 sombra)
{
    InitializeBakedGI(p, gi, sombra);
#if defined(LIGHTMAP_ON)
    if (_Apagon > 0.003)
    {
        float2 uv = (p.staticLightmapUV - unity_LightmapST.zw) / unity_LightmapST.xy;
        half a = SAMPLE_TEXTURE2D_LOD(_MapaVentana, sampler_LinearClamp, uv * _VentanaST.xy + _VentanaST.zw, 0).r;
        half b = SAMPLE_TEXTURE2D_LOD(_MapaVecino, sampler_LinearClamp, uv * _VecinoST.xy + _VecinoST.zw, 0).r;
        half3 oscuras = (a * a * _LuzVentana.rgb + b * b * _LuzVecino.rgb) * NBP_ESCALA_MAPA;
        gi = lerp(gi, oscuras, _Apagon);
    }
#elif defined(_AFUERA)
    half y = p.normalWS.y;
    gi = lerp(_AfueraMedio.rgb, y > 0 ? _AfueraCielo.rgb : _AfueraPiso.rgb, abs(y));
#endif
}

#define InitializeBakedGI LuzDelKinder

#endif
