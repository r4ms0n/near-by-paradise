using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// La campanita de arriba a la derecha. Suena y se asoma un renglón cuando llega algo; al tocarla se abre la lista. Aquí también se junta cómo
    /// anda la maestra para saber qué le falta (ver <see cref="Notificaciones"/>).
    /// </summary>
    public class Campanita : MonoBehaviour
    {
        public static Campanita I { get; private set; }

        const float Ancho = 640f, AltoFila = 108f, Encabezado = 92f;
        const int Caben = 6;
        public readonly Notificaciones Notas = new();

        Ficha campana;
        Image globo;
        Text cuantas, asomaTexto;
        RectTransform hoja, asoma;
        CanvasGroup asomaVelo;
        Image asomaIcono, asomaFicha;
        readonly List<GameObject> filas = new();
        readonly Queue<(string texto, string icono, Color color)> porAsomar = new();
        AudioSource sonido;
        int dibujada = -1;
        float revisar, tiembla, asomaHasta;

        public bool Abierta => hoja.gameObject.activeSelf;

        public static Campanita Crear(RectTransform padre, float x, float y)
        {
            var c = new GameObject("Campanita", typeof(RectTransform)).AddComponent<Campanita>();
            c.transform.SetParent(padre, false);
            Graficos.Llenar((RectTransform)c.transform);
            c.Construir(x, y);
            return c;
        }

        void Awake() => I = this;

        void Construir(float x, float y)
        {
            campana = Ficha.Crear("Campana", transform, new Vector2(1, 1), new Vector2(x, y), 92f, Graficos.Hex("#E9A21C"), "campana", null, Alternar);
            globo = Hud.Imagen("Globo", campana.transform, Graficos.Circulo(), Graficos.Fresa);
            Hud.Centrar(globo.rectTransform, new Vector2(1, 1), new Vector2(-8, -8), new Vector2(38, 38));
            cuantas = Hud.Texto(globo.transform, 25, Color.white, titulo: true);
            Graficos.Llenar(cuantas.rectTransform);
            cuantas.horizontalOverflow = HorizontalWrapMode.Overflow;

            // lo que se asoma un momento al llegar algo
            asoma = (RectTransform)new GameObject("Asoma", typeof(RectTransform), typeof(CanvasGroup)).transform;
            asoma.SetParent(transform, false);
            asoma.anchorMin = asoma.anchorMax = new Vector2(1, 1);
            asoma.pivot = new Vector2(1, 0.5f);
            asoma.anchoredPosition = new Vector2(x - 58f, y);              // a la izquierda de la campana: abajo está el botón de travesuras
            asomaVelo = asoma.GetComponent<CanvasGroup>();
            asomaVelo.blocksRaycasts = false;
            var fondo = Hud.Capsula("Fondo", asoma, Vector2.zero, Vector2.zero, new Vector2(100, 66), Graficos.Piloncillo);
            Graficos.Llenar(fondo);
            asomaFicha = Hud.Imagen("Ficha", asoma, Graficos.Circulo(), Graficos.Sol);
            Hud.Centrar(asomaFicha.rectTransform, new Vector2(1, 0.5f), new Vector2(-33, 0), new Vector2(52, 52));
            asomaIcono = Hud.Imagen("Icono", asomaFicha.transform, null, Graficos.Tinta);
            Graficos.Llenar(asomaIcono.rectTransform, 11f);
            asomaTexto = Hud.Texto(asoma, 26, Color.white);
            asomaTexto.alignment = TextAnchor.MiddleRight;
            asoma.gameObject.SetActive(false);

            hoja = Hud.Imagen("Lista", transform, Graficos.Redondeado(), new Color(0.075f, 0.082f, 0.135f, 0.94f)).rectTransform;
            var im = hoja.GetComponent<Image>();
            im.type = Image.Type.Sliced;
            im.raycastTarget = true;
            hoja.anchorMin = hoja.anchorMax = hoja.pivot = new Vector2(1, 1);
            hoja.anchoredPosition = new Vector2(-36, y - 58f);
            var t = Hud.Texto(hoja, 44, Graficos.Sol, titulo: true);
            t.text = "Pendientes";
            t.alignment = TextAnchor.MiddleLeft;
            Hud.Centrar(t.rectTransform, new Vector2(0, 1), new Vector2(200, -50), new Vector2(330, 70));
            Ficha.Crear("Cerrar", hoja, new Vector2(1, 1), new Vector2(-54, -50), 62f, Graficos.Carmin, "cerrar", null, Alternar);
            hoja.gameObject.SetActive(false);

            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            Notas.Llego += n =>
            {
                Debug.Log($"[NBP] campanita: {n.titulo}{(n.detalle != null ? " · " + n.detalle : "")}");
                porAsomar.Enqueue((n.titulo, n.icono, n.urgente ? Graficos.Fresa : n.novedad ? Graficos.Sol : Graficos.Cielo));
            };
            Notas.Cumplida += n =>
            {
                Debug.Log($"[NBP] campanita: se cumplió «{n.titulo}»");
                if (n.alCumplir != null) porAsomar.Enqueue((n.alCumplir, "listo", Graficos.Verde));
            };
        }

        public bool Sobre(Vector2 p) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)campana.transform, p) || (Abierta && RectTransformUtility.RectangleContainsScreenPoint(hoja, p));

        public void Mostrar(bool si)
        {
            if (gameObject.activeSelf != si) gameObject.SetActive(si);
        }

        public void Alternar()
        {
            bool abrir = !Abierta;
            hoja.gameObject.SetActive(abrir);
            if (abrir) { Notas.Leer(); porAsomar.Clear(); asomaHasta = 0f; } else Notas.Cerrar();
        }

        void Update()
        {
            if ((revisar -= Time.deltaTime) <= 0f) { revisar = 0.5f; Juntar(); }
            if (dibujada != Notas.Version) Dibujar();
            Asomar();
            // se mece al sonar, y de vez en cuando si hay algo urgente
            if (tiembla > 0f)
            {
                tiembla = Mathf.Max(0f, tiembla - Time.unscaledDeltaTime);
                campana.Icono.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(tiembla * 26f) * 20f * Mathf.Clamp01(tiembla));
            }
            campana.Icono.color = Notas.Urge && !Abierta ? Color.Lerp(Color.white, Graficos.Fresa, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : Color.white;
        }

        void Asomar()
        {
            bool aviso = Hud.I != null && Hud.I.Avisando;
            if (aviso && asoma.gameObject.activeSelf) asomaHasta += Time.deltaTime;      // se esconde y sigue después
            bool libre = Time.time >= asomaHasta && !aviso;
            if (libre && porAsomar.Count > 0 && !Abierta)
            {
                var (texto, icono, color) = porAsomar.Dequeue();
                asomaTexto.text = texto;
                float ancho = Mathf.Min(asomaTexto.preferredWidth + 4f, 720f);
                bool dos = asomaTexto.preferredWidth > 720f;
                float alto = dos ? 84f : 66f;
                asoma.sizeDelta = new Vector2(ancho + 116f, alto);
                Hud.Centrar(asomaTexto.rectTransform, new Vector2(1, 0.5f), new Vector2(-72f - ancho / 2f, 0), new Vector2(ancho, alto));
                Hud.Tallar((RectTransform)asoma.GetChild(0), alto);
                asomaIcono.sprite = Graficos.Icono(icono);
                asomaFicha.color = color;
                asomaHasta = Time.time + (porAsomar.Count > 2 ? 1.8f : 3.4f);
                asomaVelo.alpha = 0f;
                asoma.gameObject.SetActive(true);
                if (icono != "listo") { tiembla = 1f; sonido.PlayOneShot(Sonidos.Campanilla(), 0.35f); }
            }
            if (!asoma.gameObject.activeSelf) return;
            bool sigue = Time.time < asomaHasta;
            asomaVelo.alpha = Mathf.MoveTowards(asomaVelo.alpha, sigue && !aviso ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (!sigue && asomaVelo.alpha <= 0f) asoma.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ la lista

        void Dibujar()
        {
            dibujada = Notas.Version;
            int n = Notas.SinLeer;
            globo.gameObject.SetActive(n > 0);
            cuantas.text = n.ToString();
            foreach (var f in filas) Destroy(f);
            filas.Clear();
            int hay = Mathf.Min(Notas.Todas.Count, Caben);
            hoja.sizeDelta = new Vector2(Ancho, Encabezado + Mathf.Max(1, hay) * AltoFila + 22f);
            if (hay == 0) { Fila(0, "listo", Graficos.Verde, "Todo en orden", "Cuando haga falta algo, aquí te avisamos."); return; }
            for (int i = 0; i < hay; i++)
            {
                var x = Notas.Todas[i];
                Fila(i, x.icono, x.urgente ? Graficos.Fresa : x.novedad ? Graficos.Sol : Graficos.Cielo, x.titulo, x.detalle);
            }
        }

        void Fila(int i, string icono, Color color, string titulo, string detalle)
        {
            var fila = Hud.Imagen("Fila", hoja, Graficos.Redondeado(), new Color(1, 1, 1, 0.06f));
            fila.type = Image.Type.Sliced;
            Hud.Centrar(fila.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -Encabezado - AltoFila * (i + 0.5f)), new Vector2(Ancho - 44f, AltoFila - 12f));
            filas.Add(fila.gameObject);
            var ficha = Hud.Imagen("Ficha", fila.transform, Graficos.Circulo(), color);
            Hud.Centrar(ficha.rectTransform, new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(66, 66));
            var ic = Hud.Imagen("Icono", ficha.transform, Graficos.Icono(icono), color == Graficos.Sol ? Graficos.Tinta : Color.white);
            Graficos.Llenar(ic.rectTransform, 14f);
            const float ancho = Ancho - 44f - 124f;
            void Renglon(string s, int tam, Color c, float y, float alto, bool seco)
            {
                var t = Hud.Texto(fila.transform, tam, c);
                t.text = s;
                t.alignment = TextAnchor.MiddleLeft;
                t.resizeTextForBestFit = true;
                t.verticalOverflow = VerticalWrapMode.Truncate;        // sin esto no se encoge
                t.resizeTextMinSize = 15;
                t.lineSpacing = 0.78f;                                  // Kalam trae mucho aire entre renglones
                t.resizeTextMaxSize = tam + 4;
                Hud.Centrar(t.rectTransform, new Vector2(0, 0.5f), new Vector2(104 + ancho / 2f, y), new Vector2(ancho, alto));
            }
            if (string.IsNullOrEmpty(detalle)) { Renglon(titulo, 27, Color.white, 0, 84, true); return; }
            Renglon(titulo, 28, Color.white, 21, 40, true);
            Renglon(detalle, 22, new Color(1, 1, 1, 0.72f), -18, 48, false);
        }

        // ------------------------------------------------------------ qué le falta a la maestra

        void Juntar()
        {
            var v = VidaMaestra.I;
            if (v == null || CicloDiaNoche.I == null) return;
            var d = v.Digestion;
            var h = v.Higiene;
            var ex = v.Expediente;
            float ahora = MemoriaPapel.Ahora;
            var r = CicloDiaNoche.I.Reloj;
            bool sabe = Manual.Sabe;
            Notas.Pendiente("retortijon", Diarrea.Activa, "¡Corre a un baño!", "Algo te cayó mal y no va a esperar.", "tripas", urgente: true, alCumplir: "Ya pasó");
            Notas.Pendiente("consecuencia", Consecuencias.Pendiente != null, Consecuencias.Pendiente, "Se quita en cuanto cumplas.", "alerta", urgente: true, alCumplir: "Consecuencia cumplida");
            Notas.Pendiente("grupo", !ex.entregoHoy && Turno.TocaEntregar(r.Hora, r.FinDeSemana), "Es la hora de la salida",
                Grupos.I != null && Grupos.I.EnFila ? "Lleva a tu grupo a la reja antes de la 1:20." : "Forma a tu grupo desde el pizarrón y llévalo a la reja antes de la 1:20.", "grupo", urgente: true);
            Notas.Pendiente("hambre", d.ConHambre, "Tienes hambre", "No puedes correr. Come en la cafetería o con doña Teófila.", "comida", alCumplir: "Ya comiste");
            // de santa no hay medidores: el cuerpo avisa por aquí
            Notas.Pendiente("bano", !sabe && !Diarrea.Activa && (d.amarillo >= 75f || d.cafe >= 75f), "Tienes ganas de ir al baño", "Cualquier taza que sirva y que esté libre.", "taza", alCumplir: "Qué alivio");
            Notas.Pendiente("toalla", sabe && h.YaCasi(ahora), h.Pasada(ahora) ? "Cámbiate la toalla" : "Ya casi te toca cambiarte la toalla",
                h.Pasada(ahora) ? "Se te pasó la hora y ya huele." : h.bolso > 0 ? $"Traes {Olor.Cuantas(h.bolso)} de repuesto." : "No traes repuesto: pide en dirección o compra con doña Teófila.", "toalla", urgente: h.Pasada(ahora), alCumplir: "Toalla nueva");
            Notas.Pendiente("limpiate", h.Sucia, "Límpiate", h.Olor(ahora) > 0.4f ? "Ya hueles mal. Con papel, con una toalla o en la regadera." : "Con papel, con una toalla o en la regadera.", "limpiar", urgente: h.Olor(ahora) > 0.4f, alCumplir: "Ya quedaste limpia");
            Notas.Pendiente("manos", ManosSucias.Hay, "Lávate las manos", "En cualquier lavabo con agua, antes de que alguien te las vea.", "agua", alCumplir: "Manos limpias");
            Notas.Pendiente("traje", Vestuario.ConTraje && Vestuario.Traje.Sucia, "Traes el traje de baño sucio", "Quítatelo en el vestidor de maestras.", "ropa", alCumplir: "Otra vez con tu ropa");
            Notas.Pendiente("alberca", CuartoDeMaquinas.I != null && !CuartoDeMaquinas.I.Niveles.SePuedeNadar, CuartoDeMaquinas.I != null && CuartoDeMaquinas.I.Niveles.llenando ? "La alberca se está llenando" : "La alberca se quedó sin agua",
                "Se llena con el botón verde del cuarto de máquinas.", "nadar", alCumplir: "Alberca llena");
            Notas.Pendiente("permiso", ex.ConPermiso(ahora), "Tienes permiso para salir", $"Hasta las {Hud.Hora(ex.permisoHasta)}.", "listo");
        }
    }
}
