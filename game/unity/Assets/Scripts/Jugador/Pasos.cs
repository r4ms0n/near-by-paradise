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
            if (nombre.Contains("arena")) return Superficie.Arena;
            if (nombre.Contains("azulejo") || nombre.Contains("bano_piso")) return Superficie.Azulejo;
            if (nombre.Contains("madera") || nombre.Contains("piso_bib") || nombre.Contains("piso_direccion") || nombre.Contains("tablon")) return Superficie.Madera;
            return Superficie.Piso;
        }
    }

    /// <summary>Pasos de la maestra: suenan distinto en el pasto, la arena, la madera, el azulejo o el agua.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Pasos : MonoBehaviour
    {
        public float zancada = 0.7f;
        public float volumen = 0.35f;

        CharacterController cc;
        AudioSource fuente;
        float recorrido;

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
            if (recorrido < zancada) return;
            recorrido = 0;
            Ultima = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                ? Superficies.Desde(hit.collider.name) : Superficie.Piso;
            if (Huellas.I != null && Huellas.I.Mojada) Ultima = Superficie.Agua;
            fuente.pitch = Random.Range(0.88f, 1.12f);
            fuente.PlayOneShot(Sonidos.Paso(Ultima), volumen);
        }
    }
}
