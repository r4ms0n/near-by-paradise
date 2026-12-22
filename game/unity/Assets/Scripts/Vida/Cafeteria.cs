using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>La barra de la cafetería: el menú y la caja abren la misma lista. Lo que se compra queda en la mano, listo para comerse donde sea.</summary>
    public class Cafeteria : Interactuable
    {
        [Tooltip("Muestras de la vitrina: «comida_<id>» de kinder.py")]
        public MeshFilter[] muestras;
        public string texto = "Ver el menú";

        public override string Accion => texto;
        public override Gesto Gesto => Gesto.Presionar;
        public override void Usar(Manos manos) => Hud.I.AbrirMenu(this);

        /// Devuelve si se compró.
        public bool Comprar(Platillo p)
        {
            var manos = Manos.I;
            if (manos.Cargando != null) { Hud.I?.Aviso("Primero suelta lo que traes en la mano."); return false; }
            if (Juana.I != null && !Juana.I.Atiende()) return false;
            bool enAyunas = VidaMaestra.I.Digestion.EstaEnAyunas(p);
            if (!VidaMaestra.I.Comprar(p)) return false;
            Juana.I?.Vendio(p, enAyunas);
            Dar(p, muestras.First(m => m.name == "comida_" + p.id));
            return true;
        }

        public static void Dar(Platillo p, MeshFilter muestra)
        {
            var a = Alimento.Crear(p, muestra, Manos.I.PuntoCarga);
            Manos.I.Tomar(a.Agarrable);
        }
    }
}
