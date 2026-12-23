using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La maestra en el agua: flota con la cabeza de fuera, bucea si mira hacia abajo y avanza, y se echa clavados (de la orilla o del
    /// trampolín). Bajo el agua todo se ve azul y se oye apagado. Para los clavados hay que traer el traje de baño.
    /// </summary>
    public class Nado : MonoBehaviour
    {
        public static Nado I { get; private set; }

        /// Qué tanto sobresalen los ojos al flotar.
        const float OjosAfuera = 0.14f;

        ControladorPrimeraPersona control;
        CharacterController cc;
        AudioLowPassFilter apagado;
        AudioSource sonido;

        public bool EnAgua { get; private set; }
        public bool Sumergida { get; private set; }
        public bool Clavandose { get; private set; }
        public int Clavados { get; private set; }

        void Awake()
        {
            I = this;
            control = GetComponent<ControladorPrimeraPersona>();
            cc = GetComponent<CharacterController>();
            apagado = control.camara.gameObject.AddComponent<AudioLowPassFilter>();
            apagado.cutoffFrequency = 650f;
            apagado.enabled = false;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
        }

        /// En qué agua está: la alberca o el pozo.
        public IAgua Donde { get; private set; }
        public Aire Aire { get; } = new();
        /// Cuántos metros tiene encima.
        public float Metros => Sumergida && Donde != null ? Mathf.Max(0f, Donde.Nivel - control.camara.position.y) : 0f;

        void Update()
        {
            var a = Aguas.En(transform.position);
            if (!Clavandose)
            {
                bool dentro = a != null && transform.position.y < a.Nivel - 0.36f;
                if (dentro) Donde = a;
                if (dentro != EnAgua) { if (dentro) Entrar(); else Salir(); }
            }
            a = Aguas.En(control.camara.position);
            bool abajo = a != null && control.camara.position.y < a.Nivel - 0.01f;
            bool tenia = !Aire.SinAire;
            Aire.Avanzar(Time.deltaTime, abajo);
            if (Aire.SinAire && tenia)
            {
                Hud.I?.Aviso("¡Te quedaste sin aire! ¡Arriba, arriba!", 3f);
                EscaleraMarina.Soltar();
                Debug.Log("[NBP] buceo: sin aire");
            }
            if (abajo)
            {
                Donde = a;
                apagado.cutoffFrequency = Aire.Oido(Metros);
                Hud.I?.Hondura(Aire.Penumbra(Metros), Aire.Queda < Aire.Poco ? 1f - Aire.Queda / Aire.Poco : 0f);
            }
            if (abajo == Sumergida) return;
            Sumergida = apagado.enabled = abajo;
            Hud.I?.BajoElAgua(abajo);
        }

        void Entrar()
        {
            EnAgua = true;
            Salpicar(0.6f);
            if (Donde is Pozo) { Debug.Log("[NBP] pozo: en el agua"); if (!Vestuario.ConTraje) Hud.I?.Aviso("El agua está helada. Y tú, con todo y ropa."); return; }
            string agua = CuartoDeMaquinas.I != null ? CuartoDeMaquinas.I.Caldera.AlEntrar : null;
            if (Vestuario.ConTraje && agua != null) Hud.I?.Aviso(agua);
            if (!Vestuario.ConTraje) Hud.I?.Aviso("¡Te metiste con todo y ropa! Quedaste empapada.");
            Debug.Log($"[NBP] alberca: en el agua · {(Vestuario.ConTraje ? "con traje" : "con ropa")}");
        }

        void Salir()
        {
            EnAgua = false;
            Huellas.I?.Mojar();
            Debug.Log("[NBP] alberca: fuera del agua");
        }

        void Salpicar(float fuerza)
        {
            var a = Donde ?? Alberca.I;
            Salpicadura.Crear(new Vector3(transform.position.x, a.Nivel, transform.position.z), fuerza, a.Gotas);
            sonido.pitch = Mathf.Lerp(1.15f, 0.9f, Mathf.Clamp01(fuerza - 0.5f));
            sonido.PlayOneShot(Sonidos.Clavado(fuerza > 1.2f), Mathf.Clamp01(0.45f + fuerza * 0.35f));
        }

        /// Velocidad vertical en el agua. Flota hasta sacar los ojos; mirando hacia abajo y avanzando, se hunde.
        public float Vertical(float actual, float pitch, float avance)
        {
            float meta = Donde.Nivel + OjosAfuera - control.altoOjos;
            if (Aire.SinAire) return Mathf.MoveTowards(actual, 2.6f, 7f * Time.deltaTime);
            float v = pitch > 25f && avance > 0.3f ? -Mathf.Sin(pitch * Mathf.Deg2Rad) * 1.6f : Mathf.Clamp((meta - transform.position.y) * 2.2f, -1.2f, 1.4f);
            return Mathf.MoveTowards(actual, v, 7f * Time.deltaTime);
        }

        public void Subir(Vector3 escalera, Vector3 salida)
        {
            var dentro = escalera - salida;
            control.Teleportar(salida, salida + new Vector3(-dentro.x, 1.2f, -dentro.z));
        }

        // ------------------------------------------------------------ clavados

        static bool SinTraje()
        {
            if (Vestuario.ConTraje) return false;
            Hud.I?.Aviso("Primero ponte el traje de baño: está en el clóset y te cambias en el vestidor de maestras.", 4.5f);
            return true;
        }

        public void ClavadoDesdeLaOrilla(bool bomba)
        {
            if (Clavandose || SinTraje()) return;
            var a = Alberca.I;
            var dir = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            // busca la orilla hacia donde mira
            float orilla = -1f;
            for (float d = 0f; d < 3f; d += 0.05f) if (a.Dentro(transform.position + dir * d)) { orilla = d; break; }
            var cae = transform.position + dir * (orilla + 1.6f);
            if (orilla < 0f || !a.Dentro(cae)) { Hud.I?.Aviso("Desde aquí no se puede: ponte de frente al agua."); return; }
            if (!CuartoDeMaquinas.I.Niveles.SePuedeNadar) { Hud.I?.Aviso("¡No hay agua! La alberca se llena desde el cuarto de máquinas."); return; }
            if (!Alberca.SePuedeClavar(Aguas.Honda(a, cae))) { Hud.I?.Aviso("Aquí está bajito. Los clavados, del lado hondo (2.50 m)."); return; }
            var borde = transform.position + dir * Mathf.Max(0f, orilla - 0.12f);
            StartCoroutine(Clavarse(transform.position, borde, dir, 2.5f, bomba));
        }

        public void ClavadoDelTrampolin(Vector3 atras, Vector3 punta, bool bomba)
        {
            if (Clavandose || SinTraje()) return;
            if (!CuartoDeMaquinas.I.Niveles.SePuedeNadar) { Hud.I?.Aviso("¡No hay agua! La alberca se llena desde el cuarto de máquinas."); return; }
            StartCoroutine(Clavarse(atras, punta, Vector3.ProjectOnPlane(punta - atras, Vector3.up).normalized, 4.3f, bomba));
        }

        IEnumerator Clavarse(Vector3 desde, Vector3 borde, Vector3 dir, float salto, bool bomba)
        {
            var a = Alberca.I;
            Donde = a;
            Clavandose = true;
            Manos.I?.Soltar();
            cc.enabled = false;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, ojos = control.altoOjos, pitch = 8f;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            void Camara() { control.camara.localPosition = new Vector3(0, ojos, 0); control.camara.localRotation = Quaternion.Euler(pitch, 0, 0); }

            // camina a la orilla y toma impulso
            float dura = Mathf.Max(0.35f, Vector3.Distance(desde, borde) / 2.4f);
            for (float t = 0; t < 1f; t += Time.deltaTime / dura)
            {
                transform.position = Vector3.Lerp(desde, borde, t) + Vector3.up * (Mathf.Abs(Mathf.Sin(t * dura * 7f)) * 0.03f);
                Camara();
                yield return null;
            }
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)          // se agacha y la tabla (o la orilla) la empuja
            {
                transform.position = borde + Vector3.down * (Mathf.Sin(t * Mathf.PI) * (salto > 3f ? 0.20f : 0.10f));
                Camara();
                yield return null;
            }

            // en el aire: el clavado entra de cabeza; la bombita, encogida
            var pies = borde;
            var v = dir * 2.3f + Vector3.up * salto;
            float alto = control.altoOjos, cae = 0f;
            while (cae < 4f && pies.y + ojos > a.Nivel)
            {
                cae += Time.deltaTime;
                v += Vector3.down * (9.8f * Time.deltaTime);
                pies += v * Time.deltaTime;
                float u = Mathf.Clamp01((salto - v.y) / (salto + 5f));
                pitch = bomba ? Mathf.Lerp(0f, 42f, u) : Mathf.Lerp(-12f, 78f, Mathf.SmoothStep(0f, 1f, u));
                ojos = Mathf.Lerp(alto, bomba ? 0.75f : 0.55f, Mathf.SmoothStep(0f, 1f, u));
                transform.position = pies;
                Camara();
                yield return null;
            }
            Clavados++;
            EnAgua = true;
            Salpicar(bomba ? 1.7f : 1.05f);
            Debug.Log($"[NBP] alberca: {(bomba ? "bombita" : "clavado")} {Clavados} · {cae:F2} s en el aire · fondo a {a.Profundidad(pies):F2} m");

            // bajo el agua: se desliza, voltea hacia la superficie y sube hasta que ya le cabe el cuerpo parado
            var ojo = pies + Vector3.up * ojos;
            float fondo = a.Nivel - a.Profundidad(ojo) + 0.45f, hasta = Mathf.Max(fondo, a.Nivel - (bomba ? 1.0f : 1.5f)), entrada = pitch;
            for (float t = 0; t < 1f; t += Time.deltaTime / (bomba ? 1.1f : 1.5f))
            {
                var sigue = ojo + dir * ((bomba ? 0.3f : 2.4f) * (1f - t) * Time.deltaTime);
                if (a.Dentro(sigue + dir * 0.45f)) ojo = sigue;
                float baja = Mathf.Sin(Mathf.Clamp01(t * 1.25f) * Mathf.PI * 0.62f);
                ojo.y = Mathf.Lerp(a.Nivel, hasta, baja);
                pitch = Mathf.Lerp(entrada, -20f, Mathf.SmoothStep(0f, 1f, t * 1.4f));
                transform.position = ojo + Vector3.down * alto;
                ojos = alto;
                Camara();
                yield return null;
            }
            float libre = -a.Profundidad(ojo) + 0.04f + alto;                // a esta altura los pies ya libran el fondo
            while (ojo.y < libre)
            {
                ojo.y += 1.3f * Time.deltaTime;
                transform.position = ojo + Vector3.down * alto;
                pitch = Mathf.MoveTowards(pitch, 0f, 40f * Time.deltaTime);
                Camara();
                yield return null;
            }
            cc.enabled = true;
            control.Orientar(yaw, pitch);
            Clavandose = false;
        }
    }
}
