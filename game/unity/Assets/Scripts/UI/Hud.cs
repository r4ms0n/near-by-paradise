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
        Button botonAccion, botonLanzar, botonExtra, botonExtra2, botonCuerpo;
        readonly System.Collections.Generic.List<Button> menuCuerpo = new();
        float menuHasta;
        Text textoAccion, textoExtra, textoExtra2, textoAviso, textoObjetivo, textoExpediente, textoReloj, textoLugar;
        GameObject panelAviso, panelObjetivo, panelVideo;
        RawImage imagenVideo;
        Text textoPausa;
        Television tvActual;
        float avisoHasta, lugarHasta;
        static readonly Color Amarillo = Graficos.Hex("#D9A81E");
        Image agua;
        GameObject panelEstado;
        Text textoEstado;
        Text subtitulo;
        float subtituloHasta;
        GameObject panelLugar;
        PanelLista lista;
        Button botonExpediente;
        /// El video, el menú o el expediente tapan la pantalla: mientras, no hay botones ni se camina.
        bool Tapada => panelVideo.activeSelf || lista.Abierto;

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
            (botonExtra.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonExtra.transform, p)) ||
            (botonExtra2.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonExtra2.transform, p)) ||
            (botonCuerpo.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonCuerpo.transform, p)) ||
            menuCuerpo.Exists(b => b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, p)) ||
            (botonExpediente.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botonExpediente.transform, p)) ||
            Tapada;

        void Update()
        {
            // botón de acción contextual
            bool disimula = Disimulo.I != null && Disimulo.I.Activo;          // mientras tanto, sin botones
            var accion = Tapada || disimula ? null : manos.TextoAccion;
            botonAccion.gameObject.SetActive(accion != null);
            if (accion != null) textoAccion.text = accion;
            botonLanzar.gameObject.SetActive(!Tapada && manos.Cargando != null && !manos.Embarrando && !disimula);
            var extra = Tapada || disimula ? null : manos.TextoAccion2;
            botonExtra.gameObject.SetActive(extra != null);
            if (extra != null) { textoExtra.text = extra; botonExtra.image.color = extra == Manos.Amarillo ? Amarillo : Graficos.Cielo; }
            var extra2 = Tapada || disimula ? null : manos.TextoAccion3;
            botonExtra2.gameObject.SetActive(extra2 != null);
            if (extra2 != null) textoExtra2.text = extra2;

            // el menú de travesuras se cierra solo
            botonCuerpo.gameObject.SetActive(!Tapada && !disimula);
            bool abierto = Time.time < menuHasta && !Tapada && !disimula;
            foreach (var b in menuCuerpo) if (b.gameObject.activeSelf != abierto) b.gameObject.SetActive(abierto);

            // joystick: aparece donde se pone el dedo
            var e = Entrada.I;
            bool activo = e != null && e.JoystickActivo;
            baseJoystick.gameObject.SetActive(activo);
            joystickGuia.gameObject.SetActive(!activo && !Tapada);
            if (activo)
            {
                float s = raiz.lossyScale.x;
                baseJoystick.position = e.JoystickOrigen;
                puntaJoystick.position = e.JoystickPunta;
                baseJoystick.sizeDelta = Vector2.one * (e.RadioJoystick * 2f / s);
            }

            panelAviso.SetActive(Time.time < avisoHasta);
            subtitulo.enabled = Time.time < subtituloHasta && !panelVideo.activeSelf;
            var pendiente = Consecuencias.Pendiente;
            panelObjetivo.SetActive(pendiente != null);
            if (pendiente != null) textoObjetivo.text = "Consecuencia: " + pendiente;
            var ex = VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
            if (ex != null) textoExpediente.text = $"${ex.dinero} · {ex.Rango}";
            var reloj = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            if (reloj != null) textoReloj.text = $"{reloj.NombreDia} {reloj.Texto} · {HorarioEscolar.Nombre(reloj.Periodo)}";
            var estado = Estado();
            panelEstado.SetActive(estado != null && !panelVideo.activeSelf);
            if (estado != null) textoEstado.text = estado;
            panelLugar.SetActive(Time.time < lugarHasta && !panelAviso.activeSelf);
            if (panelVideo.activeSelf && tvActual != null) textoPausa.text = tvActual.Video.isPlaying ? "Pausa" : "Seguir";
        }

        /// Cómo anda la maestra: con traje de baño, o sucia y sin limpiarse.
        static string Estado()
        {
            string traje = Vestuario.ConTraje ? (Vestuario.Traje.Sucia ? "Traje de baño sucio" : "Traje de baño") : null;
            string sucia = Cuerpo.I != null && Cuerpo.I.Sucia ? $"Sucia de {Cuerpo.I.Colores}: límpiate" : null;
            string manos = ManosSucias.Hay ? $"Manos sucias de {ManosSucias.Colores}: lávatelas" : null;
            string camara = SistemaCamaras.I != null && SistemaCamaras.I.LaVe != null ? $"● Te ve la cámara: {SistemaCamaras.I.LaVe.lugar}" : null;
            var h = VidaMaestra.I != null ? VidaMaestra.I.Higiene : null;
            float ahora = MemoriaPapel.Ahora;
            string toalla = h == null || !h.YaCasi(ahora) ? null : h.Pasada(ahora) ? "Cámbiate la toalla: ya huele" : "Ya casi te toca cambiarte la toalla";
            var ex = VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
            string permiso = ex != null && ex.ConPermiso(ahora) ? $"Con permiso hasta las {Hora(ex.permisoHasta)}" : null;
            string todo = null;
            foreach (var s in new[] { camara, permiso, toalla, traje, sucia, manos }) if (s != null) todo = todo == null ? s : $"{todo} · {s}";
            return todo;
        }

        public static string Hora(float absoluta) { float h = Mathf.Repeat(absoluta, 24f); return $"{(int)h}:{(int)((h - (int)h) * 60f):00}"; }

        /// Velo azul mientras tiene los ojos bajo el agua.
        public void BajoElAgua(bool si) => agua.enabled = si;

        public void Aviso(string texto, float segundos = 3.5f)
        {
            textoAviso.text = texto;
            avisoHasta = Time.time + segundos;
            Debug.Log($"[NBP] aviso: {texto}");
        }

        /// Lo que dice un personaje: letra blanca chica en la parte de abajo, sin caja.
        public void Subtitulo(string quien, string texto, float segundos)
        {
            subtitulo.text = $"{quien}: {texto}";
            subtituloHasta = Time.time + segundos;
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

        // ------------------------------------------------------------ menú y expediente

        /// La lista de la cafetería. Se queda abierta si no alcanzó el dinero.
        public void AbrirMenu(Cafeteria barra)
        {
            int dinero = VidaMaestra.I.Expediente.dinero;
            var filas = new System.Collections.Generic.List<PanelLista.Renglon>();
            foreach (var p in Menu.EnVenta)
                filas.Add(new PanelLista.Renglon
                {
                    titulo = $"{p.nombre} · ${p.precio}", detalle = p.Efecto, boton = "Comprar", apagado = p.precio > dinero,
                    alTocar = () => { if (barra.Comprar(p)) CerrarPaneles(); },
                });
            Abrir($"Cafetería · traes ${dinero}", filas, columnas: 2);
        }

        /// Lo de doña Teófila: primero lo que se va a la bolsa y luego los dulces.
        public void AbrirTienda(Tiendita t)
        {
            var v = VidaMaestra.I;
            int dinero = v.Expediente.dinero;
            var filas = new System.Collections.Generic.List<PanelLista.Renglon>();
            foreach (var a in Surtido.EnVenta)
                filas.Add(new PanelLista.Renglon { titulo = $"{a.nombre} · ${a.precio}", detalle = a.detalle, boton = "Comprar", alTocar = () => { if (t.Comprar(a)) CerrarPaneles(); } });
            foreach (var p in Menu.Dulces)
                filas.Add(new PanelLista.Renglon { titulo = $"{p.nombre} · ${p.precio}", detalle = p.Efecto, boton = "Comprar", alTocar = () => { if (t.Comprar(p)) CerrarPaneles(); } });
            Abrir($"Doña Teófila · traes ${dinero}", filas, columnas: 2);
        }

        /// Al entrar: cuál de las cuatro es. La contraseña llega con el servidor.
        public void EscogerMaestra()
        {
            var filas = new System.Collections.Generic.List<PanelLista.Renglon>();
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                string id = Cuenta.Ids[g - 1];
                filas.Add(new PanelLista.Renglon { titulo = Cuenta.Nombre(id), detalle = $"Salón {g}{(g == 1 ? " · su grupo tiene natación a las 9:30" : g == 4 ? " · desayuna a las 11" : "")}", boton = "Entrar",
                    alTocar = () => { Cuenta.Entrar(id); lista.Cerrar(); controlador.Bloqueado = false; VidaMaestra.I.Entrar(); } });
            }
            lista.Mostrar("¿Quién eres?", filas, conCerrar: false);
            controlador.Bloqueado = true;
        }

        /// Rango, dinero y medallas: se abre al tocar el letrero del dinero.
        public void AbrirExpediente()
        {
            var e = VidaMaestra.I.Expediente;
            int faltan = Rangos.Faltan(e.puntos);
            var filas = new System.Collections.Generic.List<PanelLista.Renglon>
            {
                new() { titulo = $"{Cuenta.NombreDe(Cuenta.Grupo)} · maestra {e.Rango} · {e.puntos} puntos", boton = "Cambiar", alTocar = () => { VidaMaestra.I.Guardar(); Cuenta.Salir(); Aviso("La próxima vez que abras el juego podrás escoger a otra maestra."); CerrarPaneles(); }, detalle = $"Gana ${Rangos.Sueldo(e.Rango)} por día" + (faltan > 0 ? $" · le faltan {faltan} puntos para subir" : " · es el rango más alto") },
            };
            var h = VidaMaestra.I.Higiene;
            float ahora = MemoriaPapel.Ahora;
            filas.Add(new PanelLista.Renglon
            {
                titulo = h.EnPeriodo(ahora) ? $"En tus días · toalla de {h.HorasPuesta(ahora):F0} h" : $"Tu periodo llega en {Cuantos(Mathf.CeilToInt(h.Faltan(ahora) / 24f), "día")}",
                detalle = $"Aguanta {h.Aguanta(ahora):F0} h · repuestos: {h.bolso} en el bolso, {h.casillero} en tu casillero · secretos {e.secretos.Count} de {Secretos.Total}",
            });
            // las que ya ganó primero; no caben todas
            foreach (var m in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(Medallas.Todas, m => e.Tiene(m.id)), 6))
            {
                bool ganada = e.Tiene(m.id);
                filas.Add(new PanelLista.Renglon { titulo = ganada || !m.secreta ? m.nombre : "Medalla secreta", detalle = (ganada ? "Ganada · " : "") + (ganada || !m.secreta ? m.como : "Nadie sabe cómo se gana"), apagado = !ganada });
            }
            Abrir($"Expediente · ${e.dinero} · {Cuantos(e.diasTrabajados, "día")} · {Cuantos(e.quejasTotal, "queja")} · {Cuantos(Consecuencias.Estrellas, "estrella")}", filas);
        }

        static string Cuantos(int n, string que) => n == 1 ? $"1 {que}" : $"{n} {que}s";

        void Abrir(string titulo, System.Collections.Generic.List<PanelLista.Renglon> filas, int columnas = 1)
        {
            if (Disimulo.I.Activo) return;
            lista.Mostrar(titulo, filas, columnas);
            controlador.Bloqueado = true;
        }

        public void AbrirLista(string titulo, System.Collections.Generic.List<PanelLista.Renglon> filas) => Abrir(titulo, filas);

        public bool PanelAbierto => lista.Abierto;

        public void CerrarPaneles()
        {
            if (panelVideo.activeSelf) CerrarVideo();
            if (!lista.Abierto) return;
            lista.Cerrar();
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

            agua = Imagen("Agua", transform, null, new Color(0.05f, 0.36f, 0.46f, 0.50f));
            Graficos.Llenar(agua.rectTransform);
            agua.enabled = false;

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

            botonExtra = Boton("Extra", raiz, new Vector2(1, 0), new Vector2(-440, 400), new Vector2(180, 180), Graficos.Cielo, out textoExtra, 32);
            botonExtra.onClick.AddListener(() => manos.Accion2());
            botonExtra.gameObject.SetActive(false);
            botonExtra2 = Boton("Extra2", raiz, new Vector2(1, 0), new Vector2(-230, 500), new Vector2(180, 180), Graficos.Hex("#7A4A21"), out textoExtra2, 32);
            botonExtra2.onClick.AddListener(() => manos.Accion3());
            botonExtra2.gameObject.SetActive(false);

            // travesuras del cuerpo: un botón chico arriba a la derecha que abre tres opciones
            botonCuerpo = Boton("Cuerpo", raiz, new Vector2(1, 1), new Vector2(-105, -185), new Vector2(150, 150), new Color(0.55f, 0.36f, 0.62f, 0.85f), out var tcu, 25);
            tcu.text = "Travesura";
            botonCuerpo.onClick.AddListener(() => menuHasta = Time.time < menuHasta ? 0f : Time.time + 6f);
            void Opcion(string texto, Color color, float x, System.Action hacer)
            {
                var b = Boton("Cuerpo_" + texto, raiz, new Vector2(1, 1), new Vector2(x, -185), new Vector2(150, 150), color, out var t, 27);
                t.text = texto;
                b.onClick.AddListener(() => { menuHasta = 0f; hacer(); });
                b.gameObject.SetActive(false);
                menuCuerpo.Add(b);
            }
            Opcion("Pedo", Graficos.Hex("#5F8F4E"), -275, () => Cuerpo.I.Pedo());
            Opcion(Manos.Amarillo, Amarillo, -445, () => Cuerpo.I.Dejar(EstadoPapel.Pipi));
            Opcion(Manos.Cafe, Graficos.Hex("#7A4A21"), -615, () => Cuerpo.I.Dejar(EstadoPapel.Popo));
            Opcion("Cambiar toalla", Graficos.Hex("#9C4452"), -785, () => Cuerpo.I.QuitarseToalla());

            // subtítulos: sin fondo; un contorno oscuro delgado los hace legibles sobre paredes claras
            subtitulo = Texto(raiz, 30, Color.white);
            Centrar(subtitulo.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 78), new Vector2(1080, 100));
            subtitulo.alignment = TextAnchor.LowerCenter;
            var contorno = subtitulo.gameObject.AddComponent<Outline>();
            contorno.effectColor = new Color(0, 0, 0, 0.85f);
            contorno.effectDistance = new Vector2(1.6f, -1.6f);
            subtitulo.enabled = false;

            panelAviso = Panel("Aviso", raiz, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1100, 110), new Color(0.17f, 0.18f, 0.26f, 0.88f), out textoAviso, 36, Color.white).gameObject;
            panelObjetivo = Panel("Objetivo", raiz, new Vector2(0, 1), new Vector2(730, -190), new Vector2(700, 110), Graficos.Crema, out textoObjetivo, 32, Graficos.Tinta).gameObject;
            Panel("Reloj", raiz, new Vector2(0, 1), new Vector2(250, -60), new Vector2(440, 80), Graficos.Crema, out textoReloj, 30, Graficos.Tinta);
            panelEstado = Panel("Estado", raiz, new Vector2(0, 1), new Vector2(695, -300), new Vector2(630, 92), new Color(0.55f, 0.36f, 0.62f, 0.9f), out textoEstado, 27, Color.white).gameObject;
            panelEstado.SetActive(false);
            panelLugar = Panel("Lugar", raiz, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(700, 100), new Color(1f, 0.79f, 0.24f, 0.92f), out textoLugar, 40, Graficos.Tinta).gameObject;
            panelLugar.SetActive(false);
            botonExpediente = Boton("Expediente", raiz, new Vector2(1, 1), new Vector2(-190, -60), new Vector2(320, 80), Graficos.Crema, out textoExpediente, 32);
            textoExpediente.color = Graficos.Tinta;
            botonExpediente.onClick.AddListener(AbrirExpediente);
            Barras.Crear(raiz);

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
            lista = PanelLista.Crear(transform, CerrarPaneles);
        }

        static RectTransform Nuevo(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            return (RectTransform)go.transform;
        }

        internal static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color)
        {
            var img = Nuevo(nombre, padre).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static void Centrar(RectTransform rt, Vector2 ancla, Vector2 pos, Vector2 tam)
        {
            rt.anchorMin = rt.anchorMax = ancla;
            rt.anchoredPosition = pos;
            rt.sizeDelta = tam;
        }

        internal static Text Texto(Transform padre, int tam, Color color)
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

        internal static Button Boton(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, out Text texto, int tamTexto)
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
