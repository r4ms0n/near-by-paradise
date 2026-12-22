using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Se fija en quién está cerca de la maestra cuando huele: si se pasó de hora con la toalla o no se limpió. No hay queja en dirección,
    /// pero da pena y cuesta puntos. La directora, además, le sugiere qué hacer y le da permiso.
    /// </summary>
    public class Olor : MonoBehaviour
    {
        public static Olor I { get; private set; }
        public int VecesNotada { get; private set; }

        readonly System.Random azar = new(System.Environment.TickCount + 67);
        readonly List<Personaje> gente = new();
        float revisar, buscar, calma;
        bool avisoToalla, avisoPasada, avisoSucia, enPeriodo;

        static readonly string[] Toalla = { "«Maestra, huele como a moneda…»", "«¿Qué huele? ¿Es usted, maestra?»", "«Maestra, ¿se lastimó? Huele raro.»" };
        static readonly string[] Bano = { "«¡Fuchi! Maestra, ¿pisó algo?»", "«Maestra, huele a baño.»", "«¿Quién se hizo? Yo no fui.»", "Un niño se tapa la nariz con el suéter." };

        void Awake() => I = this;

        static Higiene H => VidaMaestra.I.Higiene;

        void Update()
        {
            revisar -= Time.deltaTime;
            if (revisar > 0f || VidaMaestra.I == null) return;
            revisar = 0.5f;
            float ahora = MemoriaPapel.Ahora;
            Avisar(ahora);
            if (Time.time < calma || (Disimulo.I != null && Disimulo.I.Activo) || (Nado.I != null && Nado.I.EnAgua)) return;
            float olor = H.Olor(ahora), sensible = GestorTravesuras.I.sensibilidad;
            if (olor < Higiene.SeNota) return;
            if (Time.time > buscar) { buscar = Time.time + 3f; gente.Clear(); gente.AddRange(FindObjectsByType<Personaje>()); }
            foreach (var p in gente)
            {
                if (p == null || !p.PuedeNotar || p.Ocupada) continue;
                if (azar.NextDouble() >= Olfato.PorSegundo(olor, Vector3.Distance(p.transform.position, transform.position)) * 0.5f * sensible) continue;
                p.NotarOlor(transform.position, H.EsPorLaToalla(ahora));
                Notada(p.name);
                return;
            }
            var sala = GestorZonas.I.SalaActual;
            if (sala?.id is "biblioteca" or "direccion" || Personaje.HayAlguienCon(transform.position)) return;       // ahí hay alguien de verdad
            var g = Ocupacion.Ahora(sala?.id);
            if (azar.NextDouble() >= Olfato.PorSegundo(olor, g) * 0.5f * sensible) return;
            var dicen = H.EsPorLaToalla(ahora) ? Toalla : Bano;
            Hud.I?.Aviso(Ocupacion.HayNinos(g) ? dicen[azar.Next(dicen.Length)] : "Dos compañeras se abanican y te miran de reojo.", 3.8f);
            Notada(sala?.nombre ?? "el patio");
        }

        void Notada(string quien)
        {
            VecesNotada++;
            calma = Time.time + 45f;
            VidaMaestra.I.Expediente.Pena();
            Debug.Log($"[NBP] olor: se dieron cuenta ({quien}) · {H.Olor(MemoriaPapel.Ahora):F2} · {(H.EsPorLaToalla(MemoriaPapel.Ahora) ? "toalla" : "sin limpiarse")} · {VidaMaestra.I.Expediente.puntos} puntos");
        }

        /// Lo que ella misma siente, una vez cada cosa.
        void Avisar(float ahora)
        {
            bool si = H.EnPeriodo(ahora), casi = H.YaCasi(ahora), pasada = H.Pasada(ahora), sucia = H.Sucia && H.Olor(ahora) > 0.4f;
            if (si && !enPeriodo) { Hud.I?.Aviso($"Te llegó tu periodo. Traes {Cuantas(H.bolso)} de repuesto: cámbiate cada 12 horas.", 4.5f); Debug.Log("[NBP] higiene: empieza el periodo"); }
            else if (pasada && !avisoPasada) Hud.I?.Aviso("Ya se te pasó la hora de cambiarte la toalla. Se empieza a notar…", 4f);
            else if (casi && !pasada && !avisoToalla) Hud.I?.Aviso(H.bolso > 0 ? "Ya casi te toca cambiarte la toalla." : "Ya casi te toca cambiarte la toalla y no traes repuesto. Pide permiso en dirección.", 4f);
            else if (sucia && !avisoSucia) Hud.I?.Aviso("Hueles mal. Límpiate con papel, con una toalla o en la regadera.", 4f);
            enPeriodo = si; avisoToalla = casi; avisoPasada = pasada; avisoSucia = sucia;
        }

        public static string Cuantas(int n) => n == 0 ? "ninguna" : n == 1 ? "una" : n.ToString();
    }
}
