using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Quién encuentra lo que dejó la maestra. Si llega gente al espacio (según el horario) antes que la intendenta, lo descubren
    /// y casi siempre saben quién fue: queja en dirección. Donde hay un personaje de verdad (Ivette, la directora) lo encuentra él.
    /// </summary>
    public class Vigilancia : MonoBehaviour
    {
        public static Vigilancia I { get; private set; }

        /// Qué tan seguido atinan a que fue la maestra.
        public const float SabenQuien = 0.8f;

        /// Lo ya revisado: con qué gente se tiró el dado (cada cambio de gente es otra oportunidad), y lo ya descubierto.
        readonly Dictionary<IEvidencia, Gente> revisadas = new();
        readonly HashSet<IEvidencia> descubiertas = new();
        readonly System.Random azar = new(System.Environment.TickCount + 29);
        float revisar;

        void Awake() => I = this;

        public bool Descubierta(IEvidencia e) => descubiertas.Contains(e);
        /// La encontró un personaje: ya no la «encuentra» nadie más.
        public void Marcar(IEvidencia e) => descubiertas.Add(e);

        /// ¿La acusan? Si la vieron, siempre; si es anónima, nunca (a menos que ande con las manos sucias: sola se delata); lo demás, casi siempre.
        public static bool LaAcusan(bool anonima, bool vista, double dado, float sensibilidad) =>
            vista || (!anonima && dado < SabenQuien * Mathf.Max(1f, sensibilidad));

        static bool LaVeUnPersonaje(string sala) => sala is "biblioteca" or "direccion";

        void Update()
        {
            revisar -= Time.deltaTime;
            if (revisar > 0) return;
            revisar = 1f;
            Quejas.Avisar();
            foreach (var e in Evidencias.TodasALaVista.Where(e => e.Queja != null && !descubiertas.Contains(e)).ToArray())
            {
                var sala = GestorZonas.I.SalaEn(e.Punto);
                if (LaVeUnPersonaje(sala?.id)) continue;
                var gente = Ocupacion.Ahora(sala?.id);
                if (revisadas.TryGetValue(e, out var antes) && antes == gente) continue;
                revisadas[e] = gente;
                if (azar.NextDouble() >= Ocupacion.Descubre(gente) * GestorTravesuras.I.sensibilidad) continue;
                descubiertas.Add(e);
                string lugar = sala?.nombre ?? "el patio";
                Debug.Log($"[NBP] descubierto: {e.Queja} en {lugar} por {gente}");
                if (e is Necesidad { Autor: not null } ajena) { Ajenas.I.Descubrieron(ajena); continue; }
                if (LaAcusan(e.Anonima && !ManosSucias.Hay, e.VistaEnElActo || SistemaCamaras.I.Cinta.HayPrueba(e.Punto), azar.NextDouble(), GestorTravesuras.I.sensibilidad))
                {
                    Hud.I?.Aviso($"¡Encontraron lo que dejaste! ({lugar})");
                    Quejas.Levantar(e.Queja.Value, lugar, e.Zona);
                }
                else Hud.I?.Aviso($"Encontraron algo en {lugar}… y nadie sabe quién fue.");
            }
            foreach (var e in revisadas.Keys.Where(k => k is Object o && o == null).ToArray()) { revisadas.Remove(e); descubiertas.Remove(e); }
        }
    }
}
