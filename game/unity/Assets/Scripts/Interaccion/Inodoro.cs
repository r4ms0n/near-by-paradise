using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nbp
{
    /// <summary>Inodoro: jalar la cadena hace sonar la descarga y el agua da vueltas.</summary>
    public class Inodoro : Interactuable
    {
        public Material materialAgua;
        public float radioAgua = 0.13f;

        [Tooltip("Clausurado: no baja el agua")]
        public bool descompuesto;

        public bool Descargando { get; private set; }
        public int Descargas { get; private set; }

        AudioSource sonido;

        void Start()
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.spatialBlend = 1f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.maxDistance = 14f;
            sonido.playOnAwake = false;
        }

        public override bool Disponible => !Descargando;
        public override string Accion => "Jalar la cadena";

        public override void Usar(Manos manos)
        {
            if (!descompuesto) { StartCoroutine(Descargar()); return; }
            Hud.I?.Aviso("No sirve. Hay que echarle agua con la cubeta.");
            Debug.Log($"[NBP] mueble: {name} descompuesto");
        }

        IEnumerator Descargar()
        {
            Descargando = true;
            Descargas++;
            sonido.PlayOneShot(Sonidos.Descarga(), 0.8f);
            Debug.Log($"[NBP] mueble: {name} descarga {Descargas}");

            // remolino: un disco de agua que gira y se hace chiquito
            var remolino = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(remolino.GetComponent<Collider>());
            remolino.name = "remolino";
            SceneManager.MoveGameObjectToScene(remolino, gameObject.scene);
            remolino.transform.position = transform.position + Vector3.up * 0.012f;
            remolino.GetComponent<Renderer>().sharedMaterial = materialAgua;
            float t = 0;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float r = radioAgua * 2f * Mathf.Lerp(1f, 0.25f, t / 2.2f);
                remolino.transform.localScale = new Vector3(r, 0.004f, r * 1.2f);
                remolino.transform.Rotate(0, 540f * Time.deltaTime, 0, Space.World);
                yield return null;
            }
            Destroy(remolino);
            yield return new WaitForSeconds(0.6f);
            Descargando = false;
        }
    }
}
