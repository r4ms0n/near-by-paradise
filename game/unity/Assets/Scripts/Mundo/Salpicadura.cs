using UnityEngine;

namespace Nbp
{
    /// <summary>Gotas que saltan al caer al agua. Se borra sola en un segundo.</summary>
    public class Salpicadura : MonoBehaviour
    {
        const int Gotas = 26;
        const float Dura = 1.1f;
        Transform[] gotas;
        Vector3[] velocidad;
        float edad, piso;

        public static void Crear(Vector3 donde, float fuerza, Material material)
        {
            var s = new GameObject("salpicadura").AddComponent<Salpicadura>();
            s.transform.position = donde;
            s.piso = donde.y - 0.1f;
            s.gotas = new Transform[Gotas];
            s.velocidad = new Vector3[Gotas];
            for (int i = 0; i < Gotas; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(s.transform, false);
                float a = i * 2.4f, lejos = Random.Range(0.5f, 1.7f) * fuerza;
                g.transform.localScale = Vector3.one * Random.Range(0.025f, 0.075f);
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                s.gotas[i] = g.transform;
                s.velocidad[i] = new Vector3(Mathf.Cos(a) * lejos, Random.Range(1.8f, 4.4f) * Mathf.Sqrt(fuerza), Mathf.Sin(a) * lejos);
            }
            Destroy(s.gameObject, Dura);
        }

        void Update()
        {
            edad += Time.deltaTime;
            for (int i = 0; i < gotas.Length; i++)
            {
                velocidad[i] += Vector3.down * (9.8f * Time.deltaTime);
                gotas[i].position += velocidad[i] * Time.deltaTime;
                if (gotas[i].position.y < piso) gotas[i].gameObject.SetActive(false);
                // se estiran hacia donde van
                gotas[i].rotation = Quaternion.LookRotation(velocidad[i]);
            }
        }
    }
}
