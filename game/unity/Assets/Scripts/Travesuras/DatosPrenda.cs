using UnityEngine;

namespace Nbp
{
    public enum TipoPrenda { Traje, Toalla, Sueter }

    /// <summary>Lo que se sabe de una prenda aunque cambie de manos: de qué gancho salió, cómo se ve y qué tan sucia está.</summary>
    public class DatosPrenda
    {
        public TipoPrenda tipo;
        public string id;
        public Vector3 casa;
        public Mesh malla;
        public Material[] telas;
        public MaterialesPapel materiales;
        public bool amarillo, cafe;
        /// Alguien vio a la maestra dejarla: deja de ser anónima.
        public bool vista;

        public bool Sucia => amarillo || cafe;
        public bool Tiene(EstadoPapel e) => e == EstadoPapel.Popo ? cafe : amarillo;
        public void Manchar(EstadoPapel e) { if (e == EstadoPapel.Popo) cafe = true; else if (e == EstadoPapel.Pipi) amarillo = true; }
        public string Colores => Colorear(amarillo, cafe);
        public static string Colorear(bool amarillo, bool cafe) => amarillo && cafe ? "amarillo y café" : cafe ? "café" : amarillo ? "amarillo" : "nada";
    }
}
