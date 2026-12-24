using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>El mostrador de doña Teófila. Los dulces quedan en la mano; el papel, el jabón y las toallas se van a la bolsa.</summary>
    public class Tiendita : Interactuable
    {
        [Tooltip("Muestras del mostrador: «comida_<id>» de calles.py")]
        public MeshFilter[] muestras;
        public string texto = "Comprar";

        public override string Accion => texto;
        public override Gesto Gesto => Gesto.Presionar;
        public override void Usar(Manos manos) => Hud.I.AbrirTienda(this);

        static bool Atiende()
        {
            if (Teofila.I == null || !Teofila.I.Presente) { Hud.I?.Aviso("No hay quien atienda."); return false; }
            return Teofila.I.Atiende();
        }

        public bool Comprar(Platillo p)
        {
            if (Manos.I.Cargando != null) { Hud.I?.Aviso("Primero suelta lo que traes en la mano."); return false; }
            if (!Atiende()) return false;
            if (!VidaMaestra.I.Comprar(p)) { Teofila.I.NoFia(); return false; }
            Teofila.I.Vendio("dulce");
            Cafeteria.Dar(p, muestras.First(m => m.name == "comida_" + p.id));
            return true;
        }

        public bool Comprar(Articulo a)
        {
            if (!Atiende()) return false;
            if (Surtido.PorQueNo(a, VidaMaestra.I.Higiene, VidaMaestra.I.Mandado) is { } no) { Hud.I?.Aviso(no); return false; }
            if (!VidaMaestra.I.Comprar(a)) { Teofila.I.NoFia(); return false; }
            Teofila.I.Vendio(a.id);
            return true;
        }
    }
}
