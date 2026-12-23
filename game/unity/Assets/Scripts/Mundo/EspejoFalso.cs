using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El espejo bajo el agua del lado hondo. Con la alberca iluminada refleja; si la alberca está a oscuras y el lado del pozo tiene luz, se ve a
    /// través. Y de vez en cuando el reflejo tarda un instante de más en moverse.
    /// </summary>
    public class EspejoFalso : MonoBehaviour
    {
        public Espejo espejo;
        public Material vidrio;

        Renderer marco;
        Material luna;
        bool deja;
        float siguiente;
        public bool SeVeAtraves => deja;

        void Start()
        {
            marco = GetComponent<Renderer>();
            luna = marco.sharedMaterial;
            siguiente = Time.time + 20f;
        }

        /// ¿Se ve del otro lado? Como cualquier vidrio espía: manda el cuarto con más luz.
        public static bool Atraviesa(float luzAlberca, float luzPozo) => luzPozo > 0.6f && luzAlberca < luzPozo * 0.65f;

        void Update()
        {
            bool ahora = Atraviesa(Apagador.NivelDe("alberca"), Apagador.NivelDe(Pozo.Sala));
            if (ahora != deja)
            {
                deja = ahora;
                marco.sharedMaterial = deja ? vidrio : luna;
                espejo.Apagado = deja;
                Debug.Log($"[NBP] espejo del pozo: {(deja ? "se ve a través" : "refleja")}");
            }
            if (deja || Time.time < siguiente || !espejo.Activo) return;
            siguiente = Time.time + Random.Range(25f, 70f);
            espejo.Congelar(Random.Range(0.35f, 0.8f));
        }
    }
}
