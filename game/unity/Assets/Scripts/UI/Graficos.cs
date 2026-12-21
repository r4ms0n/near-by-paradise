using UnityEngine;

namespace Nbp
{
    /// <summary>Recursos visuales de la interfaz hechos por código: círculo, caja redondeada, fuente y colores.</summary>
    public static class Graficos
    {
        public static readonly Color Tinta = Hex("#2B2D42");
        public static readonly Color Crema = Hex("#FFF8EC");
        public static readonly Color Sol = Hex("#FFC93C");
        public static readonly Color Fresa = Hex("#FF6B6B");
        public static readonly Color Cielo = Hex("#3DA5F5");

        static Font fuente;
        static Sprite circulo, redondeado;

        public static Font Fuente => fuente ? fuente : fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

        public static Sprite Circulo()
        {
            if (circulo) return circulo;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float r = n / 2f - 1;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return circulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100);
        }

        /// Caja con esquinas redondas (9-slice).
        public static Sprite Redondeado()
        {
            if (redondeado) return redondeado;
            const int n = 96, radio = 36;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radio, n - radio);
                float cy = Mathf.Clamp(y + 0.5f, radio, n - radio);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radio - d) * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return redondeado = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(radio, radio, radio, radio));
        }

        public static void Llenar(RectTransform rt, float margen = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margen, margen);
            rt.offsetMax = new Vector2(-margen, -margen);
        }
    }
}
