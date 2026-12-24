using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Interfaz táctil en horizontal: mira al centro; a la izquierda, el joystick, la hora y los medidores; a la derecha, las acciones en
    /// pastillas, correr, el dinero, la campanita (<see cref="Campanita"/>) y las travesuras; y las ventanas. Se construye por código.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }

        public Manos manos;
        public ControladorPrimeraPersona controlador;

        RectTransform raiz, baseJoystick, puntaJoystick, joystickGuia;
        Pastilla accion, extra, extra2, lanzar;
        Ficha correr, travesura;
        Image puntaImagen;
        readonly System.Collections.Generic.List<Ficha> menuCuerpo = new();
        float menuHasta;
        Text textoAviso, textoExpediente, textoRango, textoHora, textoPeriodo, textoLugar, textoCamara, textoPausa;
        Image iconoHora;
        RectTransform panelAviso, panelCamara;
        CanvasGroup veloAviso, veloLugar;
        GameObject panelVideo;
        RawImage imagenVideo;
        Television tvActual;
        float avisoHasta, lugarHasta;
        static readonly Color Amarillo = Graficos.Hex("#E3AE1B"), Cafe = Graficos.Hex("#8A5529");
        Image agua;
        Text subtitulo;
        float subtituloHasta;
        PanelLista lista;
        Descubrimiento descubrimiento;
        Campanita campanita;
        Button botonExpediente;
        string horaPuesta;
        /// El video, el menú o el expediente tapan la pantalla: mientras, no hay botones ni se camina.
        bool Tapada => panelVideo.activeSelf || lista.Abierto || descubrimiento.Abierta;

        void Awake()
        {
            I = this;
            Construir();
        }

        void Start()
        {
            if (Entrada.I != null) Entrada.I.SobreBoton = SobreBoton;
        }

        static bool Encima(Component c, Vector2 p) => c.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)c.transform, p);

        bool SobreBoton(Vector2 p) =>
            Tapada || Encima(accion, p) || Encima(extra, p) || Encima(extra2, p) || Encima(lanzar, p) || Encima(correr, p) || Encima(travesura, p) ||
            menuCuerpo.Exists(b => Encima(b, p)) || Encima(botonExpediente, p) || campanita.Sobre(p);

        void Update()
        {
            // lo que se puede hacer con lo que se apunta o se carga: una columna de pastillas que crece hacia arriba
            bool disimula = Disimulo.I != null && Disimulo.I.Activo;          // mientras tanto, sin botones
            bool sin = Tapada || disimula;
            accion.Poner(sin ? null : manos.TextoAccion);
            var segunda = sin ? null : manos.TextoAccion2;
            extra.Poner(segunda, segunda == Manos.Amarillo ? Amarillo : Graficos.Anil);
            extra2.Poner(sin ? null : manos.TextoAccion3);
            lanzar.Poner(!sin && manos.Cargando != null && !manos.Embarrando ? "Lanzar" : null);
            float y = 246f;
            foreach (var b in new[] { accion, extra, extra2, lanzar })
            {
                if (!b.gameObject.activeSelf) continue;
                b.Altura(y + b.Alto / 2f);
                y += b.Alto + 16f;
            }

            // correr: el aro es el aire que le queda
            bool puedeCorrer = !sin && controlador.PuedeCorrer;
            if (correr.gameObject.activeSelf != puedeCorrer) correr.gameObject.SetActive(puedeCorrer);
            if (puedeCorrer)
            {
                var al = controlador.Aliento;
                correr.Lleno.fillAmount = al.Queda;
                correr.Lleno.color = al.Agotada ? Graficos.Fresa : controlador.Corriendo ? Graficos.Sol : Graficos.Bandera;
                correr.Icono.color = al.Agotada ? new Color(1, 1, 1, 0.45f) : controlador.Corriendo ? Graficos.Tinta : Color.white;
            }

            // las travesuras no se ven hasta que las descubre; el menú se cierra solo
            bool sabe = Manual.Sabe, algo = Manual.PuedePedo && !sin;
            if (travesura.gameObject.activeSelf != algo) travesura.gameObject.SetActive(algo);
            bool abierto = Time.time < menuHasta && algo;
            for (int i = 0; i < menuCuerpo.Count; i++)
            {
                bool va = abierto && (i == 0 || sabe);
                if (menuCuerpo[i].gameObject.activeSelf == va) continue;
                menuCuerpo[i].gameObject.SetActive(va);
                if (va) menuCuerpo[i].GetComponent<Pulsar>().Brotar();
            }
            campanita.Mostrar(!Tapada);

            // joystick: aparece donde se pone el dedo; si se empuja de más, corre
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
                puntaImagen.color = controlador.Corriendo ? Graficos.Sol : new Color(1, 1, 1, 0.92f);
            }

            veloAviso.alpha = Mathf.MoveTowards(veloAviso.alpha, Time.time < avisoHasta ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            veloLugar.alpha = Mathf.MoveTowards(veloLugar.alpha, Time.time < lugarHasta && Time.time >= avisoHasta && !Tapada ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            subtitulo.enabled = Time.time < subtituloHasta && !panelVideo.activeSelf;
            var ex = VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
            if (ex != null) { textoExpediente.text = $"${ex.dinero}"; textoRango.text = ex.Rango.ToString(); }
            Reloj();
            var c = SistemaCamaras.I != null ? SistemaCamaras.I.LaVe : null;
            bool grabando = c != null && !sin;
            if (panelCamara.gameObject.activeSelf != grabando) panelCamara.gameObject.SetActive(grabando);
            if (grabando) textoCamara.text = $"Te graba la cámara: {c.lugar}";
            if (panelVideo.activeSelf && tvActual != null) textoPausa.text = tvActual.Video.isPlaying ? "Pausa" : "Seguir";
            descubrimiento.Revisar(!sin && Time.time >= avisoHasta);
        }

        void Reloj()
        {
            var r = CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
            if (r == null) return;
            string hora = $"{r.NombreDia.Substring(0, 3)} {r.Texto}";
            if (hora == horaPuesta) return;
            horaPuesta = hora;
            textoHora.text = hora;
            textoPeriodo.text = HorarioEscolar.Nombre(r.Periodo);
            bool dia = Sol.Elevacion(r.Hora) > 0f;
            iconoHora.sprite = Graficos.Icono(dia ? "sol" : "luna");
            iconoHora.color = dia ? Graficos.Sol : Graficos.Hex("#A9C4FF");
        }

        public static string Hora(float absoluta) { float h = Mathf.Repeat(absoluta, 24f); return $"{(int)h}:{(int)((h - (int)h) * 60f):00}"; }

        /// Velo azul mientras tiene los ojos bajo el agua.
        public void BajoElAgua(bool si) => agua.enabled = si;
        /// Mientras más hondo, más oscuro; y sin aire se cierra en rojo, a latidos.
        public void Hondura(float cuanto, float ahogo)
        {
            var c = Color.Lerp(new Color(0.05f, 0.36f, 0.46f, 0.50f), new Color(0.01f, 0.05f, 0.09f, 0.80f), cuanto);
            if (ahogo > 0f) c = Color.Lerp(c, new Color(0.35f, 0.02f, 0.03f, 0.82f), ahogo * (0.35f + 0.35f * Mathf.Sin(Time.time * 8f)));
            if (agua.color != c) agua.color = c;
        }

        /// Hay un aviso al centro: la campanita espera, porque se encimaban.
        public bool Avisando => Time.time < avisoHasta || veloAviso.alpha > 0.05f;

        public void Aviso(string texto, float segundos = 3.5f)
        {
            textoAviso.text = texto;
            float ancho = Mathf.Min(textoAviso.preferredWidth + 4f, 900f);
            float alto = textoAviso.preferredWidth > 900f ? 104f : 72f;
            panelAviso.sizeDelta = new Vector2(ancho + 76f, alto);
            Tallar(panelAviso, alto);
            avisoHasta = Time.time + segundos;
            Debug.Log($"[NBP] aviso: {texto}");
        }

        /// Se descubrió algo grande: la tarjeta sale en cuanto no haya nada más pasando.
        public void Descubrir(string dibujo, string titulo, string texto, string premio) => descubrimiento.Encolar(dibujo, titulo, texto, premio, 2.6f);
        public Descubrimiento Tarjeta => descubrimiento;

        /// Lo que dice un personaje: letra blanca en la parte de abajo, sin caja, y su nombre de su color.
        public void Subtitulo(string quien, string texto, float segundos)
        {
            subtitulo.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Graficos.ColorDe(quien))}>{quien}:</color> {texto}";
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
                filas.Add(new PanelLista.Renglon { titulo = Cuenta.Nombre(id), detalle = $"Salón {Agenda.Salon(g)}{(g == 1 ? " · su grupo tiene natación a las 9:30" : g == 4 ? " · desayuna a las 11" : "")}", boton = "Entrar",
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
            if (Manual.Sabe) filas.Add(new PanelLista.Renglon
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

            var mira = Imagen("Mira", raiz, Graficos.Circulo(), new Color(1, 1, 1, 0.92f));
            Centrar(mira.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12, 12));
            mira.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.06f, 0.10f, 0.55f);

            joystickGuia = Imagen("GuiaJoystick", raiz, Graficos.Aro(), new Color(1, 1, 1, 0.16f)).rectTransform;
            Centrar(joystickGuia, Vector2.zero, new Vector2(250, 250), new Vector2(220, 220));
            var flecha = Imagen("Punto", joystickGuia, Graficos.Circulo(), new Color(1, 1, 1, 0.20f));
            Centrar(flecha.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84, 84));
            var bj = Imagen("Joystick", transform, Graficos.Circulo(), new Color(0.075f, 0.082f, 0.135f, 0.38f));
            baseJoystick = bj.rectTransform;
            Graficos.Llenar(Imagen("Borde", baseJoystick, Graficos.BrilloCapsula(), new Color(1, 1, 1, 0.8f)).rectTransform);
            puntaImagen = Imagen("Punta", baseJoystick, Graficos.Circulo(), Color.white);
            puntaJoystick = puntaImagen.rectTransform;
            puntaJoystick.sizeDelta = new Vector2(104, 104);

            accion = Pastilla.Crear("Accion", raiz, 118f, Graficos.Carmin, Graficos.Hex("#E9A21C"), () => manos.Accion());
            extra = Pastilla.Crear("Extra", raiz, 94f, Graficos.Anil, Graficos.Rosa, () => manos.Accion2());
            extra2 = Pastilla.Crear("Extra2", raiz, 94f, Graficos.Piloncillo, Graficos.Anil, () => manos.Accion3());
            lanzar = Pastilla.Crear("Lanzar", raiz, 94f, Graficos.Bandera, Graficos.Carmin, () => manos.Lanzar());
            foreach (var b in new[] { accion, extra, extra2, lanzar }) b.gameObject.SetActive(false);

            correr = Ficha.Crear("Correr", raiz, new Vector2(1, 0), new Vector2(-116, 122), 132f, Graficos.Hex("#3A2A22"), "correr", null, () => controlador.QuiereCorrer = !controlador.QuiereCorrer).QueSeVacia(Graficos.Bandera);

            // travesuras: una ficha que abre las suyas hacia la izquierda, cuando ya las conoce
            travesura = Ficha.Crear("Travesura", raiz, new Vector2(1, 1), new Vector2(-88, -204), 108f, Graficos.Rosa, "travesura", "Travesura", () => menuHasta = Time.time < menuHasta ? 0f : Time.time + 6f);
            void Opcion(string texto, string icono, Color color, float x, System.Action hacer)
            {
                var b = Ficha.Crear("Cuerpo_" + texto, raiz, new Vector2(1, 1), new Vector2(x, -204), 108f, color, icono, texto, () => { menuHasta = 0f; hacer(); });
                b.gameObject.SetActive(false);
                menuCuerpo.Add(b);
            }
            Opcion("Pedo", "pedo", Graficos.Hex("#5F9A4C"), -222, () => Cuerpo.I.Pedo());
            Opcion(Manos.Amarillo, "pipi", Amarillo, -348, () => Cuerpo.I.Dejar(EstadoPapel.Pipi));
            Opcion(Manos.Cafe, "popo", Cafe, -474, () => Cuerpo.I.Dejar(EstadoPapel.Popo));
            Opcion("Cambiarme", "toalla", Graficos.Hex("#B24C5E"), -600, () => Cuerpo.I.QuitarseToalla());

            // subtítulos y nombre del lugar: sin caja; un contorno oscuro delgado los hace legibles sobre paredes claras
            subtitulo = Texto(raiz, 32, Color.white);
            Centrar(subtitulo.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 78), new Vector2(1080, 100));
            subtitulo.alignment = TextAnchor.LowerCenter;
            Contorno(subtitulo);
            subtitulo.enabled = false;
            textoLugar = Texto(raiz, 62, Color.white, titulo: true);
            Centrar(textoLugar.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(1000, 90));
            Contorno(textoLugar, 2.4f);
            veloLugar = textoLugar.gameObject.AddComponent<CanvasGroup>();
            veloLugar.alpha = 0f;
            veloLugar.blocksRaycasts = false;

            // lo que pasa al tocar algo («aquí no se puede») se dice en el momento; lo que queda pendiente va a la campanita
            panelAviso = Capsula("Aviso", raiz, new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(600, 72), Graficos.Piloncillo);
            textoAviso = Texto(panelAviso, 29, Color.white);
            Graficos.Llenar(textoAviso.rectTransform, 0);
            textoAviso.rectTransform.offsetMin = new Vector2(36, 0);
            textoAviso.rectTransform.offsetMax = new Vector2(-36, 0);
            veloAviso = panelAviso.gameObject.AddComponent<CanvasGroup>();
            veloAviso.alpha = 0f;
            veloAviso.blocksRaycasts = false;

            var pr = Capsula("Reloj", raiz, new Vector2(0, 1), new Vector2(36 + 185, -70), new Vector2(384, 84), Graficos.Anil);
            iconoHora = Imagen("Icono", pr, null, Color.white);
            Centrar(iconoHora.rectTransform, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(46, 46));
            textoHora = Texto(pr, 38, Graficos.Hueso, titulo: true);
            Relieve(textoHora, 2.6f);
            textoHora.alignment = TextAnchor.MiddleLeft;
            textoHora.horizontalOverflow = HorizontalWrapMode.Overflow;
            Centrar(textoHora.rectTransform, new Vector2(0, 0.5f), new Vector2(158, 0), new Vector2(170, 60));
            textoPeriodo = Texto(pr, 25, Graficos.Hueso, titulo: true);
            textoPeriodo.alignment = TextAnchor.MiddleRight;
            Centrar(textoPeriodo.rectTransform, new Vector2(1, 0.5f), new Vector2(-88, 0), new Vector2(130, 60));

            panelCamara = Capsula("Camara", raiz, new Vector2(0, 1), new Vector2(36 + 230, -290), new Vector2(480, 62), Graficos.Carmin);
            var ojo = Imagen("Icono", panelCamara, Graficos.Icono("camara"), Color.white);
            Centrar(ojo.rectTransform, new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(34, 34));
            textoCamara = Texto(panelCamara, 25, Color.white, titulo: true);
            textoCamara.alignment = TextAnchor.MiddleLeft;
            Centrar(textoCamara.rectTransform, new Vector2(0, 0.5f), new Vector2(250, 0), new Vector2(380, 50));
            panelCamara.gameObject.SetActive(false);

            var pd = Capsula("Expediente", raiz, new Vector2(1, 1), new Vector2(-36 - 150, -70), new Vector2(312, 84), Graficos.Bandera);
            pd.GetComponent<Image>().raycastTarget = true;
            var mon = Imagen("Icono", pd, Graficos.Icono("moneda"), Graficos.Sol);
            Centrar(mon.rectTransform, new Vector2(0, 0.5f), new Vector2(44, 0), new Vector2(48, 48));
            textoExpediente = Texto(pd, 38, Graficos.Hueso, titulo: true);
            Relieve(textoExpediente, 2.6f);
            textoExpediente.alignment = TextAnchor.MiddleLeft;
            Centrar(textoExpediente.rectTransform, new Vector2(0, 0.5f), new Vector2(134, 0), new Vector2(120, 60));
            textoRango = Texto(pd, 25, Graficos.Hueso, titulo: true);
            textoRango.alignment = TextAnchor.MiddleRight;
            Centrar(textoRango.rectTransform, new Vector2(1, 0.5f), new Vector2(-72, 0), new Vector2(96, 60));
            botonExpediente = pd.gameObject.AddComponent<Button>();
            botonExpediente.transition = Selectable.Transition.None;
            botonExpediente.onClick.AddListener(AbrirExpediente);
            pd.gameObject.AddComponent<Pulsar>();

            campanita = Campanita.Crear(raiz, -36 - 300 - 20 - 41, -70);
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
            var pausa = Boton("Pausa", pv, new Vector2(1, 0), new Vector2(-380, 120), new Vector2(220, 92), Graficos.Sol, out textoPausa, 36);
            textoPausa.color = Graficos.Tinta;
            pausa.onClick.AddListener(() => { if (tvActual.Video.isPlaying) tvActual.Video.Pause(); else tvActual.Video.Play(); });
            var cerrar = Boton("Cerrar", pv, new Vector2(1, 0), new Vector2(-140, 120), new Vector2(220, 92), Graficos.Fresa, out var tc, 36);
            tc.text = "Cerrar";
            cerrar.onClick.AddListener(CerrarVideo);
            panelVideo.SetActive(false);
            lista = PanelLista.Crear(transform, CerrarPaneles);
            descubrimiento = Descubrimiento.Crear(transform, () => { menuHasta = 0f; controlador.Bloqueado = true; }, () => controlador.Bloqueado = lista.Abierto || panelVideo.activeSelf);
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

        /// titulo = con la letra de cartel; si no, con la de leer.
        internal static Text Texto(Transform padre, int tam, Color color, bool titulo = false)
        {
            var t = Nuevo("Texto", padre).gameObject.AddComponent<Text>();
            t.font = titulo ? Graficos.Titulo : Graficos.Fuente;
            t.fontSize = Graficos.Tam(tam, titulo);
            if (titulo) t.fontStyle = FontStyle.Bold;           // Bahiana es de trazo delgado
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Graficos.Llenar(t.rectTransform, 14);
            return t;
        }

        /// Contorno oscuro delgado, para lo que va sin caja.
        internal static void Contorno(Text t, float grueso = 1.6f)
        {
            var c = t.gameObject.AddComponent<Outline>();
            c.effectColor = new Color(0.03f, 0.03f, 0.07f, 0.85f);
            c.effectDistance = new Vector2(grueso, -grueso);
        }

        /// Letra pintada con su sombra sólida, como en los rótulos.
        internal static void Relieve(Text t, float cuanto)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.10f, 0.03f, 0.04f, 0.92f);
            s.effectDistance = new Vector2(cuanto, -cuanto);
        }

        /// Letrero pintado: placa de color con las esquinas mordidas, su sombra y su filete crema.
        internal static RectTransform Capsula(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color fondo)
        {
            var img = Imagen(nombre, padre, Graficos.Placa(), fondo);
            Centrar(img.rectTransform, ancla, pos, tam);
            var s = img.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.05f, 0.03f, 0.04f, 0.55f);
            s.effectDistance = new Vector2(3f, -5f);
            Graficos.Llenar(Imagen("Filete", img.transform, Graficos.Filete(), Graficos.Hueso).rectTransform);
            Tallar(img.rectTransform, tam.y);
            return img.rectTransform;
        }

        /// Ajusta las esquinas de la placa a su alto.
        internal static void Tallar(RectTransform placa, float alto)
        {
            foreach (var i in new[] { placa.GetComponent<Image>(), placa.Find("Filete").GetComponent<Image>() }) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 128f / alto; }
        }

        /// Botón de las ventanas: cápsula de color.
        internal static Button Boton(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color, out Text texto, int tamTexto)
        {
            var rt = Capsula(nombre, padre, ancla, pos, tam, color);
            rt.GetComponent<Image>().raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<Pulsar>();
            texto = Texto(rt, tamTexto, Color.white, titulo: true);
            return b;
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
