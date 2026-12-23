using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Cuál de las cuatro maestras está jugando. Mientras no haya servidor no pide contraseña: se escoge al entrar y cada una tiene su propio
    /// avance en el teléfono. A las otras tres las mueve el juego.
    /// </summary>
    public static class Cuenta
    {
        public static readonly string[] Ids = { "selene", "miranda", "yunina", "diana" };
        const string Clave = "nbp.quien";
        static string quien;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => quien = null;

        /// La que juega; Selene mientras no se escoja.
        public static string Quien => quien ??= PruebaAutomatica.EnPrueba ? PruebaAutomatica.Quien : PlayerPrefs.GetString(Clave, "");
        public static bool Elegida => System.Array.IndexOf(Ids, Quien) >= 0;
        public static int Grupo => Mathf.Max(0, System.Array.IndexOf(Ids, Quien)) + 1;
        public static string Salon => "salon_" + Grupo;
        public static string Nombre(string id) => char.ToUpper(id[0]) + id.Substring(1);
        public static string NombreDe(int grupo) => Nombre(Ids[grupo - 1]);

        public static void Entrar(string id)
        {
            quien = id;
            if (PruebaAutomatica.EnPrueba) return;
            PlayerPrefs.SetString(Clave, id);
            PlayerPrefs.Save();
        }

        /// La próxima vez que se abra el juego vuelve a preguntar.
        public static void Salir() { PlayerPrefs.DeleteKey(Clave); PlayerPrefs.Save(); }

        /// Miranda trae traje sastre; las demás, vestido de manga corta (personas.py).
        public static bool MangaLarga => Quien == "miranda";
        public static Color Manga => new(0.16f, 0.17f, 0.21f);

        /// Tono de la mano en primera persona, sobre la piel del modelo.
        public static Color Piel => Quien switch
        {
            "miranda" => new Color(1.10f, 1.10f, 1.10f), "yunina" => new Color(0.46f, 0.35f, 0.31f), "diana" => new Color(1.06f, 1.04f, 1.02f), _ => new Color(0.95f, 0.86f, 0.80f),
        };
    }
}
