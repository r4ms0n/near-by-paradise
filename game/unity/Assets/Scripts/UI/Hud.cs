using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Interfaz táctil en horizontal: mira al centro, joystick a la izquierda, botón de acción contextual
    /// y botón de lanzar a la derecha, avisos, consecuencia pendiente, estrellas y video a pantalla completa.
    /// Se construye por código para no depender de prefabs.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }

        public Manos manos;
        public ControladorPrimeraPersona controlador;

        RectTransform raiz, baseJoystick, puntaJoystick, joystickGuia;
        Button botonAccion, botonLanzar;
        Text textoAccion, textoAviso, textoObjetivo, textoEstrellas, textoReloj, textoLugar;
        GameObject panelAviso, panelObjetivo, panelVideo;
        RawImage imagenVideo;
        Text textoPausa;
        Television tvActual;
        float avisoHasta, lugarHasta;
        GameObject panelLugar;

        void Awake()
        {
            I = this;
            Construir();
        }

        void Start()
        {
            if (Entrada.I != null) Entrada.I.SobreBoton = SobreBoton;
        }

        bool SobreBoton(Vector2 p) =>
            (botonAccion.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonAccion.transform, p)) ||
            (botonLanzar.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonLanzar.transform, p)) ||
            panelVideo.activeSelf;

        void Update()
        {
            // botón de acción contextual
            var accion = panelVideo.activeSelf ? null : manos.TextoAccion;
            botonAccion.gameObject.SetActive(accion != null);
            if (accion != null) textoAccion.text = accion;
            botonLanzar.gameObject.SetActive(!panelVideo.activeSelf && manos.Cargando != null);

            // joystick: aparece donde se pone el dedo
            var e = Entrada.I;
            bool activo = e != null && e.JoystickActivo;
            baseJoystick.gameObject.SetActive(activo);
            joystickGuia.gameObject.SetActive(!activo && !panelVideo.activeSelf);
            if (activo)
            {
                float s = raiz.lossyScale.x;
                baseJoystick.position = e.JoystickOrigen;
                puntaJoystick.position = e.JoystickPunta;
                baseJoystick.sizeDelta = Vector2.one * (e.RadioJoystick * 2f / s);
            }

            panelAviso.SetActive(Time.time < avisoHasta);
            var pendiente = Consecuencias.Pendiente;
            panelObjetivo.SetActive(pendiente != null);
            if (pendiente != null) textoObjetivo.text = "Consecuencia: " + pendiente;
            textoEstrellas.text = $"Estrellas: {Consecuencias.Estrellas}";
            var reloj = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            if (reloj != null) textoReloj.text = $"{reloj.NombreDia} {reloj.Texto} · {HorarioEscolar.Nombre(reloj.Periodo)}";
            panelLugar.SetActive(Time.time < lugarHasta && !panelAviso.activeSelf);
            if (panelVideo.activeSelf && tvActual != null) textoPausa.text = tvActual.Video.isPlaying ? "Pausa" : "Seguir";
        }

        public void Aviso(string texto, float segundos = 3.5f)
        {
            textoAviso.text = texto;
            avisoHasta = Time.time + segundos;
            Debug.Log($"[NBP] aviso: {texto}");
        }

        /// Nombre del lugar al entrar (por ejemplo «Baño de niñas»).
        public void Lugar(string nombre)
        {
            textoLugar.text = nombre;
            lugarHasta = Time.time + 2.5f;
            Debug.Log($"[NBP] lugar: {nombre}");
        }

        public void MostrarVideo(Television tv)
        {
            tvActual = tv;
            imagenVideo.texture = tv.Imagen;
            panelVideo.SetActive(true);
            controlador.Bloqueado = true;
        }

        void CerrarVideo()
        {
            panelVideo.SetActive(false);
            controlador.Bloqueado = false;
        }

        // ------------------------------------------------------------ construcción

        void Construir()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            // todo dentro del área segura (cámara frontal, bordes curvos)
            raiz = Nuevo("AreaSegura", transform);
            Graficos.Llenar(raiz);
            raiz.gameObject.AddComponent<AreaSegura>();

            var mira = Imagen("Mira", raiz, Graficos.Circulo(), new Color(1, 1, 1, 0.95f));
            Centrar(mira.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            mira.gameObject.AddComponent<Outline>().effectColor = new Color(0.17f, 0.18f, 0.26f, 0.6f);

            joystickGuia = Imagen("GuiaJoystick", raiz, Graficos.Circulo(), new Color(1, 1, 1, 0.18f)).rectTransform;
            Centrar(joystickGuia, Vector2.zero, new Vector2(250, 250), new Vector2(230, 230));
            baseJoystick = Imagen("Joystick", transform, Graficos.Circulo(), new Color(1, 1, 1, 0.28f)).rectTransform;
            puntaJoystick = Imagen("Punta", baseJoystick, Graficos.Circulo(), Graficos.Sol).rectTransform;
            puntaJoystick.sizeDelta = new Vector2(110, 110);

            botonAccion = Boton("Accion", raiz, new Vector2(1, 0), new Vector2(-230, 250), new Vector2(260, 260), Graficos.Sol, out textoAccion, 34);
            textoAccion.color = Graficos.Hex("#4A3500");
            botonAccion.onClick.AddListener(() => manos.Accion());
            botonLanzar = Boton("Lanzar", raiz, new Vector2(1, 0), new Vector2(-470, 170), new Vector2(180, 180), Graficos.Fresa, out var tl, 34);
            tl.text = "Lanzar";
            botonLanzar.onClick.AddListener(() => manos.Lanzar());

            panelAviso = Panel("Aviso", raiz, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1100, 110), new Color(0.17f, 0.18f, 0.26f, 0.88f), out textoAviso, 36, Color.white).gameObject;
            panelObjetivo = Panel("Objetivo", raiz, new Vector2(0, 1), new Vector2(380, -170), new Vector2(700, 120), Graficos.Crema, out textoObjetivo, 32, Graficos.Tinta).gameObject;
            Panel("Reloj", raiz, new Vector2(0, 1), new Vector2(250, -60), new Vector2(440, 80), Graficos.Crema, out textoReloj, 30, Graficos.Tinta);
            panelLugar = Panel("Lugar", raiz, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(700, 100), new Color(1f, 0.79f, 0.24f, 0.92f), out textoLugar, 40, Graficos.Tinta).gameObject;
            panelLugar.SetActive(false);
            Panel("Estrellas", raiz, new Vector2(1, 1), new Vector2(-170, -60), new Vector2(280, 80), Graficos.Crema, out textoEstrellas, 32, Graficos.Tinta);

            // video a pantalla completa
            var pv = Nuevo("Video", transform);
            Graficos.Llenar(pv);
            pv.gameObject.AddComponent<Image>().color = Color.black;
            panelVideo = pv.gameObject;
            imagenVideo = new GameObject("Imagen", typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            imagenVideo.transform.SetParent(pv, false);
            Graficos.Llenar(imagenVideo.rectTransform);
            var fit = imagenVideo.GetComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;
            var pausa = Boton("Pausa", pv, new Vector2(1, 0), new Vector2(-380, 120), new Vector2(220, 120), Graficos.Sol, out textoPausa, 36);
            pausa.onClick.AddListener(() => { if (tvActual.Video.isPlaying) tvActual.Video.Pause(); else tvActual.Video.Play(); });
            var cerrar = Boton("Cerrar", pv, new Vector2(1, 0), new Vector2(-140, 120), new Vector2(220, 120), Graficos.Fresa, out var tc, 36);
            tc.text = "Cerrar";
            cerrar.onClick.AddListener(CerrarVideo);
            panelVideo.SetActive(false);
        }

        static RectTransform Nuevo(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            return (RectTransform)go.transform;
        }

        static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color)
        {
            var img = Nuevo(nombre, padre).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Centrar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            rt.anchorMin = rt.anchorMax = ancla;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
        }

        static Text Texto(Transform padre, int tam, Color color)
        {
            var t = Nuevo("Texto", padre).gameObject.AddComponent<Text>();
            t.font = Graficos.Fuente;
            t.fontSize = tam;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Graficos.Llenar(t.rectTransform, 14);
            return t;
        }

        static Button Boton(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, out Text texto, int tamTexto)
        {
            var img = Imagen(nombre, padre, tam.x == tam.y ? Graficos.Circulo() : Graficos.Redondeado(), color);
            if (tam.x != tam.y) img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            Centrar(img.rectTransform, ancla, pos, tam);
            var b = img.gameObject.AddComponent<Button>();
            texto = Texto(img.transform, tamTexto, Color.white);
            texto.fontStyle = FontStyle.Bold;
            return b;
        }

        static RectTransform Panel(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color fondo, out Text texto, int tamTexto, Color colorTexto)
        {
            var img = Imagen(nombre, padre, Graficos.Redondeado(), fondo);
            img.type = Image.Type.Sliced;
            Centrar(img.rectTransform, ancla, pos, tam);
            texto = Texto(img.transform, tamTexto, colorTexto);
            texto.fontStyle = FontStyle.Bold;
            return img.rectTransform;
        }
    }

    /// <summary>Ajusta su rectángulo al área segura de la pantalla (cámara frontal, esquinas).</summary>
    public class AreaSegura : MonoBehaviour
    {
        Rect ultima;

        void Update()
        {
            var s = Screen.safeArea;
            if (s == ultima) return;
            ultima = s;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            rt.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
