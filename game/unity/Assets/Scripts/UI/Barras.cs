using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Los medidores de la maestra, debajo del reloj: aros que se vacían alrededor de su icono. Al principio solo se ve el de la comida; los demás
    /// salen cuando encuentra el manual (ver <see cref="Manual"/>).
    /// </summary>
    public class Barras : MonoBehaviour
    {
        class Aro { public GameObject todo; public Image lleno, icono; public Text texto; public Color normal; public float vista = -1f; public bool alarma; }

        const float Lado = 86f, Paso = 104f;
        static readonly Color Alarma = Graficos.Hex("#FF4D42");
        readonly Aro[] aros = new Aro[5];

        public static Barras Crear(RectTransform padre)
        {
            var todo = new GameObject("Barras", typeof(RectTransform)).AddComponent<Barras>();
            todo.transform.SetParent(padre, false);
            Hud.Centrar((RectTransform)todo.transform, new Vector2(0, 1), new Vector2(36, -166), Vector2.zero);
            (string, string, string)[] cuales = { ("Comida", "comida", "#6FD694"), ("Pipí", "pipi", "#FFCB3D"), ("Popó", "popo", "#C68A54"), ("Panza", "tripas", "#FF9A4D"), ("Aire", "agua", "#7AD8FF") };
            for (int i = 0; i < cuales.Length; i++) todo.aros[i] = Uno((RectTransform)todo.transform, cuales[i].Item1, cuales[i].Item2, Graficos.Hex(cuales[i].Item3), Lado / 2f + i * Paso);
            return todo;
        }

        static Aro Uno(RectTransform padre, string nombre, string icono, Color color, float x)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            Hud.Centrar((RectTransform)go.transform, new Vector2(0, 1), new Vector2(x, 0), new Vector2(Lado, Lado));
            Image Capa(string n, Sprite s, Color c, float margen)
            {
                var i = Hud.Imagen(n, go.transform, s, c);
                Graficos.Llenar(i.rectTransform, margen);
                return i;
            }
            Capa("Sombra", Graficos.Sombra(), new Color(0, 0, 0, 0.38f), -13f);
            Capa("Fondo", Graficos.Corcholata(), Graficos.Hex("#4B2A1B"), -5f);
            Capa("Dobleces", Graficos.Dobleces(), new Color(1f, 0.94f, 0.81f, 0.8f), -5f);
            Capa("Riel", Graficos.Aro(), new Color(0, 0, 0, 0.42f), 9f);
            var lleno = Capa("Lleno", Graficos.Aro(), color, 9f);
            lleno.type = Image.Type.Filled;
            lleno.fillMethod = Image.FillMethod.Radial360;
            lleno.fillOrigin = (int)Image.Origin360.Top;
            var ic = Capa("Icono", Graficos.Icono(icono), color, 26f);
            var t = Hud.Texto(go.transform, 22, Color.white, titulo: true);
            t.text = nombre;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Hud.Centrar(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -15), new Vector2(110, 30));
            Hud.Contorno(t);
            return new Aro { todo = go, lleno = lleno, icono = ic, texto = t, normal = color };
        }

        void Update()
        {
            if (VidaMaestra.I == null) return;
            var d = VidaMaestra.I.Digestion;
            bool sabe = Manual.Sabe;
            var nado = Nado.I;
            bool bucea = nado != null && nado.Aire.Queda < 0.995f;
            if (aros[4].todo.activeSelf != bucea) aros[4].todo.SetActive(bucea);
            if (bucea) Pintar(4, nado.Aire.Queda * 100f, nado.Aire.Queda < Aire.Poco);
            for (int i = 1; i < 4; i++) if (aros[i].todo.activeSelf != sabe) aros[i].todo.SetActive(sabe);
            Pintar(0, d.comida, d.ConHambre);
            if (!sabe) return;
            Pintar(1, d.amarillo, false);
            Pintar(2, d.cafe, false);
            // con retortijones, la última cuenta lo que le queda para llegar
            bool ya = Diarrea.Activa;
            Pintar(3, ya ? Diarrea.I.Queda / Retortijon.Limite * 100f : d.riesgo, ya || d.riesgo >= 50f);
            string nombre = ya ? $"¡{Mathf.CeilToInt(Diarrea.I.Queda)} s!" : "Panza";
            if (aros[3].texto.text != nombre) aros[3].texto.text = nombre;
        }

        void Pintar(int i, float cuanto, bool alarma)
        {
            var b = aros[i];
            float meta = Mathf.Clamp01(cuanto / 100f);
            // solo se toca si cambió: así la interfaz no se vuelve a dibujar en cada cuadro
            if (Mathf.Abs(meta - b.vista) > 0.004f)
            {
                b.vista = b.vista < 0f ? meta : Mathf.MoveTowards(b.vista, meta, Mathf.Max(0.004f, Time.deltaTime * 0.8f));
                b.lleno.fillAmount = b.vista;
            }
            if (!alarma && !b.alarma) return;
            b.alarma = alarma;
            float late = alarma ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7f) : 0f;
            b.lleno.color = b.icono.color = Color.Lerp(b.normal, Alarma, alarma ? 0.55f + 0.45f * late : 0f);
            b.todo.transform.localScale = Vector3.one * (1f + 0.07f * late);
        }
    }
}
