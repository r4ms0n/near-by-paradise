using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>Algo fuera de su lugar que un personaje puede encontrar: papel tirado, papel regado, un inodoro tapado.</summary>
    public interface IEvidencia
    {
        Vector3 Punto { get; }
        string Zona { get; }
        /// Está a la vista (no en la mano de la maestra, ni en la taza, ni en el bote).
        bool ALaVista { get; }
        /// Manchado: da asco, no solo coraje.
        bool Sucio { get; }
        /// Por qué se quejarían de esto en dirección; null si no llega a tanto (papel tirado).
        Motivo? Queja { get; }
        /// No hay cómo saber de quién fue (salió de un clóset que usan todos), salvo que la hayan visto en el acto.
        bool Anonima => false;
        bool VistaEnElActo => false;
        /// La intendenta lo recoge o lo arregla.
        void Limpiar();
    }

    public static class Evidencias
    {
        static readonly List<IEvidencia> vivas = new();
        /// Dónde está lo que la maestra tiene que recoger por haber sido descubierta.
        public static string ZonaPendiente { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { vivas.Clear(); ZonaPendiente = null; }

        public static void Agregar(IEvidencia e) { if (!vivas.Contains(e)) vivas.Add(e); }
        public static void Quitar(IEvidencia e) => vivas.Remove(e);

        public static IEnumerable<IEvidencia> ALaVista(string zona) => vivas.Where(e => e.Zona == zona && e.ALaVista);

        public static IEnumerable<IEvidencia> TodasALaVista => vivas.Where(e => e.ALaVista);

        public static bool Imponer(string zona)
        {
            if (!Consecuencias.Imponer("Limpia lo que ensuciaste", Consecuencias.Papel)) return false;
            ZonaPendiente = zona;
            return true;
        }

        /// Algo de ese baño quedó en su lugar. Si era lo último que faltaba, la consecuencia queda cumplida.
        public static void Resuelta(string zona, bool porLaMaestra)
        {
            if (Consecuencias.Clave != Consecuencias.Papel || zona != ZonaPendiente) return;
            if (MemoriaPapel.FaltaDe(zona) || vivas.Any(e => e.Zona == zona && e.ALaVista)) return;
            Consecuencias.Cumplir(Consecuencias.Papel);
            if (!porLaMaestra) return;
            if (zona == "biblioteca") Ivette.I?.Decir("ivette-gracias");
            else Hud.I?.Aviso("Quedó limpio. Consecuencia cumplida.");
        }
    }
}
