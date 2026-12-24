using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>
    /// Recursos de la interfaz: colores, las dos letras (Bahiana en los letreros, Kalam en lo que se lee), iconos
    /// (game/unity/interfaz.py) y formas hechas por código: cápsula, escuadra de orillas suaves, aro, brillo y sombra.
    /// </summary>
    public static class Graficos
    {
        public static readonly Color Tinta = Hex("#2B2D42");
        public static readonly Color Crema = Hex("#FFF8EC");
        public static readonly Color Sol = Hex("#FFC93C");
        public static readonly Color Fresa = Hex("#F2555A");
        public static readonly Color Cielo = Hex("#3DA5F5");
        public static readonly Color Lila = Hex("#A06BC0");
        public static readonly Color Verde = Hex("#5BC17F");
        // colores de rótulo: carmín, añil, café, verde bandera y crema
        public static readonly Color Carmin = Hex("#C4242F"), Anil = Hex("#1F4C9E"), Piloncillo = Hex("#7C4522"), Bandera = Hex("#1B7A4B"), Rosa = Hex("#D62F7F"), Hueso = Hex("#FFF0CF");
        /// El fondo de todo lo que flota: vidrio oscuro.
        public static readonly Color Noche = new(0.075f, 0.082f, 0.135f, 0.80f);

        static Font titulo, fuente;
        static Sprite circulo, redondeado, capsula, escuadra, aro, corcholata, dobleces, placa, filete, brilloCapsula, brilloEscuadra, sombra;
        static readonly Dictionary<string, Sprite> iconos = new();

        /// Nada con letra estándar. Kalam, escrita a mano: lo que dicen los personajes, los avisos y las explicaciones.
        public static Font Fuente => fuente ? fuente : fuente = Resources.Load<Font>("Interfaz/Kalam-Bold");
        /// Bahiana, de cartel: títulos, botones y travesuras.
        public static Font Titulo => titulo ? titulo : titulo = Resources.Load<Font>("Interfaz/Bahiana-Regular");

        /// Bahiana es muy angosta: pide más tamaño para leerse igual.
        public static int Tam(float tam, bool deTitulo) => Mathf.RoundToInt(tam * (deTitulo ? 1.36f : 0.96f));

        /// El color del nombre de quien habla. Los niños se reparten entre unos pocos.
        public static Color ColorDe(string quien) => quien switch
        {
            "Selene" => Hex("#6FD08C"), "Miranda" => Hex("#E8B84A"), "Yunina" => Hex("#FF9548"), "Diana" => Hex("#FF8FC0"), "Ivette" => Hex("#B4C6FF"),
            "Directora" => Hex("#FF5F5A"), "Intendenta" => Hex("#7AD0FF"), "Juana" => Hex("#5CF2DC"), "Doña Teófila" => Hex("#FFE04A"), "Una compañera" => Hex("#E3D3FF"),
            _ => DeNinos[Suma(quien) % DeNinos.Length],
        };
        static readonly Color[] DeNinos = { Hex("#C9F29B"), Hex("#FFC2A8"), Hex("#C8B6FF"), Hex("#A8F0DC"), Hex("#FFD9F0") };
        static int Suma(string s) { int n = 0; foreach (char c in s ?? "") n += c; return n; }

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

        /// Un dibujo de Resources/Interfaz: blanco, para pintarlo del color que toque.
        public static Sprite Icono(string nombre)
        {
            if (iconos.TryGetValue(nombre, out var s) && s) return s;
            s = Resources.Load<Sprite>("Interfaz/" + nombre);
            if (s == null) Debug.LogWarning($"[NBP] interfaz: falta el icono «{nombre}»");
            return iconos[nombre] = s;
        }

        // ------------------------------------------------------------ formas

        /// alfa(x, y) con x, y de -1 a 1; y = 1 es arriba.
        static Sprite Forma(int n, Func<float, float, float> alfa, float borde = 0f)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)) * 255));
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * borde);
        }

        const int N = 128;
        const float Pixel = 2f / N, R = 1f - Pixel;
        static float Dentro(float d, float suave = Pixel) => Mathf.Clamp01(0.5f - d / suave);
        static float Redondo(float x, float y) => new Vector2(x, y).magnitude - R;
        /// Superelipse: ni cuadrada ni redonda, como los iconos del teléfono.
        static float Escuadrado(float x, float y) => Mathf.Pow(Mathf.Pow(Mathf.Abs(x), 4.2f) + Mathf.Pow(Mathf.Abs(y), 4.2f), 1f / 4.2f) - R;
        /// Filo de luz arriba que se apaga hacia abajo, más un velo claro en la mitad de arriba.
        static float Luz(float d, float y) => Dentro(d) * (Mathf.Clamp01(1f - Mathf.Abs(d + Pixel * 1.6f) / (Pixel * 1.7f)) * Mathf.Lerp(0.10f, 0.62f, (y + 1f) * 0.5f) + 0.15f * Mathf.SmoothStep(0f, 1f, y));

        public static Sprite Circulo() => circulo ? circulo : circulo = Forma(N, (x, y) => Dentro(Redondo(x, y)));
        public static Sprite Capsula() => capsula ? capsula : capsula = Forma(N, (x, y) => Dentro(Redondo(x, y)), N / 2 - 1);
        public static Sprite BrilloCapsula() => brilloCapsula ? brilloCapsula : brilloCapsula = Forma(N, (x, y) => Luz(Redondo(x, y), y), N / 2 - 1);
        public static Sprite Escuadra() => escuadra ? escuadra : escuadra = Forma(N, (x, y) => Dentro(Escuadrado(x, y)));
        public static Sprite BrilloEscuadra() => brilloEscuadra ? brilloEscuadra : brilloEscuadra = Forma(N, (x, y) => Luz(Escuadrado(x, y), y));
        public static Sprite Sombra() => sombra ? sombra : sombra = Forma(N, (x, y) => { float d = Mathf.Clamp01((new Vector2(x, y).magnitude - 0.55f) / 0.45f); return (1f - d) * (1f - d); }, N / 2 - 1);
        /// Corcholata: veintiún dientes en la orilla, como las de refresco.
        static float Diente(float x, float y) => new Vector2(x, y).magnitude - (0.945f + 0.045f * Mathf.Cos(Mathf.Atan2(y, x) * 21f));
        public static Sprite Corcholata() => corcholata ? corcholata : corcholata = Forma(256, (x, y) => Dentro(Diente(x, y), 0.012f));
        /// El doblez de los dientes: rayitas de luz y sombra que solo se ven en la orilla, y el filo del centro.
        public static Sprite Dobleces() => dobleces ? dobleces : dobleces = Forma(256, (x, y) =>
        {
            float r = new Vector2(x, y).magnitude, a = Mathf.Atan2(y, x);
            float orilla = Dentro(Diente(x, y), 0.012f) * Mathf.SmoothStep(0f, 1f, (r - 0.80f) / 0.06f);
            float filo = Mathf.Clamp01(1f - Mathf.Abs(r - 0.79f) / 0.022f) * Mathf.Lerp(0.25f, 0.95f, (y + 1f) * 0.5f);
            return orilla * (0.16f + 0.42f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a * 21f)), 3f)) * Mathf.Lerp(0.45f, 1f, (y + 1f) * 0.5f) + filo;
        });

        /// Placa de rótulo: esquinas mordidas hacia adentro, como letrero de cantina.
        static float Mordida(float x, float y) { const float r = 0.36f; return Mathf.Max(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - R, r - new Vector2(1f - Mathf.Abs(x), 1f - Mathf.Abs(y)).magnitude); }
        public static Sprite Placa() => placa ? placa : placa = Forma(N, (x, y) => Dentro(Mordida(x, y)), 44);
        /// El filete pintado por dentro de la placa.
        public static Sprite Filete() => filete ? filete : filete = Forma(N, (x, y) => Mathf.Clamp01(1.5f - Mathf.Abs(Mordida(x, y) + 0.125f) / (Pixel * 1.4f)), 44);

        /// Aro de un medidor (Image de tipo Filled).
        public static Sprite Aro() => aro ? aro : aro = Forma(N, (x, y) => { float r = new Vector2(x, y).magnitude; return Dentro(r - R) * Dentro(0.80f - r); });
        /// Caja con esquinas redondas.
        public static Sprite Redondeado() => redondeado ? redondeado : redondeado = Forma(96, (x, y) =>
        {
            const float r = 36f / 48f;
            float dx = Mathf.Max(0f, Mathf.Abs(x) - (1f - r)), dy = Mathf.Max(0f, Mathf.Abs(y) - (1f - r));
            return Dentro(new Vector2(dx, dy).magnitude - r + Pixel, 2f / 48f);
        }, 36);

        /// Una cápsula de ese alto: las puntas quedan siempre redondas, mida lo que mida de largo.
        public static void Encapsular(Image img, float alto)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = (N - 2) / alto;
        }

        public static void Llenar(RectTransform rt, float margen = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margen, margen);
            rt.offsetMax = new Vector2(-margen, -margen);
        }

        // ------------------------------------------------------------ qué dibujo le toca a cada acción

        static readonly (string empieza, string icono)[] PorTexto =
        {
            ("Tomar", "mano"), ("Sacar", "mano"), ("Meter la mano", "mano"), ("Esconder", "secreto"), ("Buscar", "secreto"), ("Acusar", "alerta"),
            ("Dejar", "soltar"), ("Soltar", "soltar"), ("Colgar", "ropa"), ("Echarlo", "soltar"), ("Echarla", "soltar"), ("Tirar", "soltar"), ("Lanzar", "lanzar"),
            ("Abrir el grifo", "agua"), ("Cerrar el grifo", "agua"), ("Abrir la llave", "agua"), ("Cerrar la llave", "agua"), ("Lavar", "limpiar"), ("Enjuagar", "agua"),
            ("Abrir", "puerta"), ("Cerrar", "puerta"), ("Jalar la palanca", "palanca"), ("Usar la taza", "taza"), ("Ir al baño", "taza"), ("¡Siéntate ya!", "taza"),
            ("Sentarte", "sentarse"), ("Levantarte", "levantarse"), ("Limpiar", "limpiar"),
            ("Desenrollar", "papel"), ("Cortar", "papel"), ("Jalar más papel", "papel"), ("Poner el rollo", "papel"), ("Ya no hay papel", "papel"),
            ("Ver los dulces", "comprar"), ("Ver el menú", "comprar"), ("Comprar", "comprar"), ("Pedirle a doña", "comprar"), ("Comer", "comer"), ("Beber", "comer"),
            ("Ponerte perfume", "limpiar"), ("Ponerte", "ropa"), ("Cambiarte", "ropa"), ("Teclear", "clave"), ("Girar la perilla", "clave"), ("Tocar el timbre", "campana"),
            ("Pedir", "hablar"), ("Avisar", "hablar"), ("Formar", "grupo"), ("Prender la luz", "energia"), ("Apagar la luz", "energia"), ("Prender", "energia"), ("Apagar", "energia"),
            ("Poner un DVD", "tele"), ("Pausar", "tele"), ("Seguir viendo", "tele"), ("Cambiar el disco", "tele"), ("Ver en grande", "tele"),
            ("Echarte un clavado", "nadar"), ("Clavado", "nadar"), ("Bombita", "nadar"), ("De bombita", "nadar"), ("Salir de la alberca", "nadar"),
            ("Embarrar", "travesura"), ("Pipí", "pipi"), ("Popó", "popo"),
        };

        public static string IconoDe(string texto)
        {
            foreach (var (empieza, icono) in PorTexto) if (texto.StartsWith(empieza, StringComparison.Ordinal)) return icono;
            return "usar";
        }
    }
}
