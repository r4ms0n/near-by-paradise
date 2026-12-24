using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Cámara de vigilancia de un área común. Barre de lado a lado y se nota hacia dónde apunta: si se pasa por atrás o por debajo, no ve.
    /// Sin corriente se queda quieta, con el foco apagado. Nunca hay en baños ni vestidores.
    /// </summary>
    public class CamaraSeguridad : MonoBehaviour
    {
        public static readonly List<CamaraSeguridad> Todas = new();
        public const float Alcance = 15f, Campo = 58f, Barrido = 34f, Vuelta = 16f;

        public string id, lugar;
        public Transform mira;
        public Material focoApagado;

        Quaternion frente;
        Vector3 lente;
        Renderer dibujo;
        Material[] materiales;
        int foco = -1;
        bool prendida = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Todas.Clear();

        void OnEnable() => Todas.Add(this);
        void OnDisable() => Todas.Remove(this);

        void Start()
        {
            frente = Quaternion.LookRotation(mira.position - transform.position);
            transform.rotation = frente;
            dibujo = GetComponent<Renderer>();
            materiales = dibujo.sharedMaterials;
            foco = System.Array.FindIndex(materiales, m => m.name.StartsWith("led_rojo"));
        }

        public bool Prendida => Energia.Hay(Energia.Camaras) && Energia.HayEn(transform.position);
        public Vector3 Ojo => transform.position + transform.forward * 0.20f + Vector3.down * 0.025f;

        /// Ángulo del barrido: se detiene un momento en cada orilla.
        public static float Giro(float t) => Mathf.Clamp(Mathf.Sin(t * 2f * Mathf.PI / Vuelta) * 1.25f, -1f, 1f) * Barrido;

        void Update()
        {
            bool si = Prendida;
            if (si != prendida)
            {
                prendida = si;
                if (foco >= 0) { var m = (Material[])materiales.Clone(); if (!si) m[foco] = focoApagado; dibujo.sharedMaterials = m; }
            }
            if (si) transform.rotation = Quaternion.AngleAxis(Giro(Time.time + id.Length * 2.3f), Vector3.up) * frente;
        }

        public bool Ve(Vector3 punto)
        {
            if (!Prendida) return false;
            var d = punto - Ojo;
            float lejos = d.magnitude;
            if (lejos > Alcance || Vector3.Angle(transform.forward, d) > Campo * 0.5f) return false;
            foreach (var h in Physics.RaycastAll(Ojo, d / lejos, lejos - 0.25f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.transform.IsChildOf(transform) || h.collider is CharacterController || h.collider.attachedRigidbody != null) continue;
                if (h.collider.GetComponentInParent<Personaje>() != null || h.collider.name.StartsWith("static_vidrio")) continue;
                return false;
            }
            return true;
        }
    }
}
