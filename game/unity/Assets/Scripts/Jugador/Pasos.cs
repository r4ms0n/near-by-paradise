using UnityEngine;

namespace Nbp
{
    public enum Superficie { Piso, Pasto, Arena, Madera, Azulejo, Agua }

    /// <summary>Qué piso es, a partir del nombre del colisionador (Blender une la geometría por material: static_pasto, static_azulejo_ninas…).</summary>
    public static class Superficies
    {
        public static Superficie Desde(string nombre)
        {
            nombre = (nombre ?? "").ToLowerInvariant();
            if (nombre.Contains("agua") || nombre.Contains("charco")) return Superficie.Agua;
            if (nombre.Contains("pasto") || nombre.Contains("terreno")) return Superficie.Pasto;
            if (nombre.Contains("arena") || nombre.EndsWith("tierra")) return Superficie.Arena;
            if (nombre.Contains("azulejo") || nombre.Contains("azpiso") || nombre.Contains("azalberca") || nombre.Contains("azmuro")) return Superficie.Azulejo;
            if (nombre.Contains("madera")) return Superficie.Madera;
            return Superficie.Piso;
        }
    }

    /// <summary>
    /// Pasos de la maestra: trae tacones, y suenan distinto en el concreto, el azulejo, la madera, el pasto, la arena o el agua.
    /// Con el traje de baño va descalza. La zancada va al compás del balanceo de la cámara.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Pasos : MonoBehaviour
    {
        public float zancada = 1.3f;
        public float volumen = 0.42f;

        CharacterController cc;
        AudioSource fuente;
        float recorrido;
        int ultima = -1;
        public int Dados { get; private set; }

        public Superficie Ultima { get; private set; }

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0f;
        }

        void Update()
        {
            if (!cc.isGrounded) return;
            var v = cc.velocity;
            float rapidez = new Vector2(v.x, v.z).magnitude;
            if (rapidez < 0.3f) { recorrido = zancada * 0.6f; return; }
            recorrido += rapidez * Time.deltaTime;
            if (recorrido < zancada * (ControladorPrimeraPersona.I.Corriendo ? 1.4f : 1f)) return;
            recorrido = 0;
            Ultima = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                ? Superficies.Desde(hit.collider.name) : Superficie.Piso;
            if (Nado.I != null && Nado.I.EnAgua) Ultima = Superficie.Agua;
            // cada paso es otro, nunca el mismo dos veces seguidas
            int cual = Random.Range(0, Sonidos.VariantesPaso);
            if (cual == ultima) cual = (cual + 1) % Sonidos.VariantesPaso;
            ultima = cual;
            Dados++;
            fuente.pitch = Random.Range(0.95f, 1.05f);
            fuente.PlayOneShot(Sonidos.Paso(Ultima, cual, descalza: Vestuario.ConTraje), volumen * Random.Range(0.85f, 1f));
        }
    }
}
