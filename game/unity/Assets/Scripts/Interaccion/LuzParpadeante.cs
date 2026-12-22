using UnityEngine;

namespace Nbp
{
    /// <summary>Tubo fluorescente que ya está por fundirse: tiembla, se apaga un rato y vuelve a prender.</summary>
    public class LuzParpadeante : MonoBehaviour
    {
        public Material prendido, apagado;
        public Light luz;
        public float intensidad = 1.4f;

        Renderer tubo;
        float cambio;
        int rafaga;
        bool encendida = true;

        void Awake() => tubo = GetComponent<Renderer>();

        void Update()
        {
            if (Time.time < cambio) return;
            if (rafaga > 0)
            {
                rafaga--;
                encendida = !encendida;
                cambio = Time.time + Random.Range(0.03f, 0.12f);
            }
            else if (Random.value < 0.35f) { encendida = false; cambio = Time.time + Random.Range(0.4f, 2.2f); rafaga = Random.Range(3, 9); }
            else { encendida = true; cambio = Time.time + Random.Range(1f, 6f); rafaga = Random.Range(2, 10); }
            tubo.sharedMaterial = encendida ? prendido : apagado;
            if (luz != null) luz.enabled = encendida;
        }
    }
}
