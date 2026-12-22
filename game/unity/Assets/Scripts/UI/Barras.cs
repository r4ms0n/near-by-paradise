using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>Las cuatro barras de la maestra, debajo del reloj: comida, amarillo, café y riesgo de diarrea.</summary>
    public class Barras : MonoBehaviour
    {
        class Barra { public RectTransform llena; public Image color; public Text texto; public Color normal; public float vista = -1f; }

        const float Ancho = 172f, Alto = 22f;
        static readonly Color Alarma = Graficos.Hex("#E23B2E");
        readonly Barra[] barras = new Barra[4];

        public static Barras Crear(RectTransform padre)
        {
            var panel = Hud.Imagen("Barras", padre, Graficos.Redondeado(), new Color(0.17f, 0.18f, 0.26f, 0.72f));
            panel.type = Image.Type.Sliced;
            Hud.Centrar(panel.rectTransform, new Vector2(0, 1), new Vector2(195, -196), new Vector2(330, 172));
            var b = panel.gameObject.AddComponent<Barras>();
            (string, string)[] cuales = { ("Comida", "#5BC17F"), ("Amarillo", "#D9A81E"), ("Café", "#9A6231"), ("Diarrea", "#C98A2B") };
            for (int i = 0; i < cuales.Length; i++) b.barras[i] = Una(panel.rectTransform, cuales[i].Item1, Graficos.Hex(cuales[i].Item2), -28f - i * 38.5f);
            return b;
        }

        static Barra Una(RectTransform padre, string nombre, Color color, float y)
        {
            var t = Hud.Texto(padre, 24, Color.white);
            Hud.Centrar(t.rectTransform, new Vector2(0, 1), new Vector2(76, y), new Vector2(124, 36));
            t.alignment = TextAnchor.MiddleLeft;
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.text = nombre;
            var fondo = Hud.Imagen("Fondo", padre, null, new Color(1, 1, 1, 0.20f));
            Hud.Centrar(fondo.rectTransform, new Vector2(0, 1), new Vector2(226, y), new Vector2(Ancho, Alto));
            var llena = Hud.Imagen("Llena", fondo.transform, null, color);
            var rt = llena.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0, Alto);
            return new Barra { llena = rt, color = llena, texto = t, normal = color };
        }

        void Update()
        {
            if (VidaMaestra.I == null) return;
            var d = VidaMaestra.I.Digestion;
            Pintar(0, d.comida, d.ConHambre);
            Pintar(1, d.amarillo, false);
            Pintar(2, d.cafe, false);
            // con retortijones, la última cuenta lo que le queda para llegar
            bool ya = Diarrea.Activa;
            Pintar(3, ya ? Diarrea.I.Queda / Retortijon.Limite * 100f : d.riesgo, ya || d.riesgo >= 50f);
            string nombre = ya ? $"¡{Mathf.CeilToInt(Diarrea.I.Queda)} s!" : "Diarrea";
            if (barras[3].texto.text != nombre) barras[3].texto.text = nombre;
        }

        void Pintar(int i, float cuanto, bool alarma)
        {
            var b = barras[i];
            float meta = Mathf.Clamp01(cuanto / 100f);
            // solo se toca si cambió: así la interfaz no se vuelve a dibujar en cada cuadro
            if (Mathf.Abs(meta - b.vista) > 0.004f)
            {
                b.vista = b.vista < 0f ? meta : Mathf.MoveTowards(b.vista, meta, Mathf.Max(0.004f, Time.deltaTime * 0.8f));
                b.llena.sizeDelta = new Vector2(Ancho * b.vista, Alto);
            }
            var color = alarma && Mathf.Repeat(Time.time, 0.8f) < 0.4f ? Alarma : b.normal;
            if (b.color.color != color) b.color.color = color;
        }
    }
}
