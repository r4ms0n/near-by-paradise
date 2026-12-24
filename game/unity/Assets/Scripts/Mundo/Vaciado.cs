using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que se ve y se oye cuando el agua de la alberca se va o regresa: el remolino sobre la rejilla del fondo, que jala lo que flota, y los
    /// chorros de las bocas al llenarse.
    /// </summary>
    public class Vaciado : MonoBehaviour
    {
        const int Vueltas = 48, Anillos = 18, Brazos = 6;
        public Alberca alberca;
        public Material espuma;

        Mesh malla;
        Vector3[] v;
        Transform remolino;
        AudioSource sonido;
        Chorro[] chorros;
        float antes = 1f, corre, gira;
        /// Qué tan rápido se va el agua ahora mismo, de 0 a 1.
        public float Fuerza => corre;

        void Start()
        {
            malla = new Mesh { name = "remolino" };
            v = new Vector3[(Vueltas + 1) * (Anillos + 1)];
            var c = new Color[v.Length];
            var t = new int[Vueltas * Anillos * 6];
            int k = 0;
            for (int i = 0; i < Anillos; i++)
                for (int j = 0; j < Vueltas; j++)
                {
                    // brazos de espuma en espiral; en el ojo, el embudo va cerrado
                    if (i < Anillos - 6 && j % (Vueltas / Brazos) > 3 + i / 4) continue;
                    int a = i * (Vueltas + 1) + j, b = a + Vueltas + 1;
                    foreach (int q in new[] { a, b, a + 1, b, b + 1, a + 1 }) t[k++] = q;
                }
            Formar(0f, 1f);
            malla.vertices = v;
            malla.triangles = t;
            malla.RecalculateNormals();
            remolino = new GameObject("remolino", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            remolino.SetParent(transform, false);
            remolino.GetComponent<MeshFilter>().sharedMesh = malla;
            var r = remolino.GetComponent<MeshRenderer>();
            r.material = espuma;
            r.material.SetFloat("_Cull", 0f);
            r.material.renderQueue = 3100;                             // encima del agua, que también es transparente
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            remolino.gameObject.SetActive(false);
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = Sonidos.Gorgoteo();
            sonido.loop = true;
            sonido.spatialBlend = 0.7f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.minDistance = 4f;
            sonido.maxDistance = 45f;
            sonido.volume = 0f;
            chorros = new Chorro[alberca.bocas.Length];
            for (int i = 0; i < chorros.Length; i++) chorros[i] = Chorro.Crear(transform.parent, alberca.bocas[i].position, alberca.Profundidad(alberca.bocas[i].position) + alberca.bocas[i].position.y, 0.075f, false, espuma, espuma);      // no van pegados al agua: el agua sube y ellos se quedan
            antes = Alberca.Cantidad;
        }

        void OnDestroy() => Destroy(malla);

        /// El embudo: ancho arriba, se cierra hacia la rejilla, con estrías que lo hacen verse girar.
        void Formar(float hondo, float ancho)
        {
            for (int i = 0; i <= Anillos; i++)
            {
                // de la orilla al ojo va al ras del agua; ahí se hunde hacia la rejilla
                float u = i / (float)Anillos, plano = Mathf.Clamp01(u / 0.62f), cae = Mathf.Clamp01((u - 0.62f) / 0.38f);
                float r = (cae <= 0f ? Mathf.Lerp(2.6f, 0.62f, plano) : Mathf.Lerp(0.62f, 0.09f, Mathf.Pow(cae, 0.6f))) * ancho;
                for (int j = 0; j <= Vueltas; j++)
                {
                    float g = j / (float)Vueltas * Mathf.PI * 2f - i * 0.21f;      // la malla ya va torcida: así los brazos salen lisos
                    v[i * (Vueltas + 1) + j] = new Vector3(Mathf.Cos(g) * r, 0.02f - 0.05f * plano * plano - Mathf.Pow(cae, 1.4f) * hondo, Mathf.Sin(g) * r);
                }
            }
        }

        void Update()
        {
            float q = Alberca.Cantidad, dt = Mathf.Max(1e-4f, Time.deltaTime);
            bool baja = q < antes - 1e-6f, sube = q > antes + 1e-6f && CuartoDeMaquinas.I.Niveles.llenando;
            antes = q;
            corre = Mathf.MoveTowards(corre, baja && q > 0.004f ? 1f : 0f, dt * 1.6f);
            float suena = Mathf.Max(corre, sube ? 0.35f : 0f);
            sonido.volume = Mathf.MoveTowards(sonido.volume, suena * 0.9f, dt * 1.2f);
            sonido.pitch = Mathf.Lerp(0.75f, 1.25f, 1f - q);           // mientras menos queda, más agudo
            if (sonido.volume > 0.01f != sonido.isPlaying) { if (sonido.isPlaying) sonido.Stop(); else sonido.Play(); }
            for (int i = 0; i < chorros.Length; i++)
            {
                var boca = alberca.bocas[i].position;
                chorros[i].Abrir(sube && alberca.Nivel < boca.y - 0.05f);
                if (sube) chorros[i].Hasta(boca.y - Mathf.Max(alberca.Nivel, -alberca.Profundidad(boca)), Vector3.forward * (Mathf.Sign(alberca.rect.Centro.y - boca.z) * 1.5f));
            }

            bool hay = corre > 0.02f;
            if (remolino.gameObject.activeSelf != hay) remolino.gameObject.SetActive(hay);
            if (!hay) return;
            float hondo = Mathf.Max(0.05f, alberca.Nivel - alberca.desague.position.y);
            Formar(hondo, corre * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(hondo / 1.2f)));
            malla.vertices = v;
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            gira += dt * 310f;
            remolino.SetPositionAndRotation(new Vector3(alberca.desague.position.x, alberca.Nivel, alberca.desague.position.z), Quaternion.Euler(0, gira, 0));
        }

        readonly Collider[] cerca = new Collider[24];

        /// Todo lo que flota da vueltas y se va hacia la rejilla.
        void FixedUpdate()
        {
            if (corre < 0.1f) return;
            var ojo = new Vector3(alberca.desague.position.x, alberca.Nivel, alberca.desague.position.z);
            int n = Physics.OverlapSphereNonAlloc(ojo, 9f, cerca, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = cerca[i].attachedRigidbody;
                if (rb == null || rb.isKinematic || !alberca.Dentro(rb.position)) continue;
                var d = ojo - rb.position; d.y = 0f;
                float cae = Mathf.Clamp01(1f - d.magnitude / 9f) * corre;
                rb.AddForce((d.normalized * 3.2f + Vector3.Cross(Vector3.up, d.normalized) * 3.8f) * cae, ForceMode.Acceleration);
            }
        }
    }
}
