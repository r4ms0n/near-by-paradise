using UnityEngine;

namespace Nbp
{
    /// <summary>Ventilador de techo que gira; al apagarlo se va frenando.</summary>
    public class Ventilador : MonoBehaviour
    {
        public float vueltasPorSegundo = 1.6f;
        public bool encendido = true;
        float velocidad;

        void Update()
        {
            velocidad = Mathf.MoveTowards(velocidad, encendido ? vueltasPorSegundo : 0f, Time.deltaTime * 0.5f);
            if (velocidad > 0.001f) transform.Rotate(0, velocidad * 360f * Time.deltaTime, 0, Space.World);
        }
    }
}
