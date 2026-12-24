using UnityEngine;

namespace Nbp
{
    /// <summary>Las mochilas de un salón: están colgadas mientras su grupo está en la escuela y se van con él.</summary>
    public class Mochilas : MonoBehaviour
    {
        public int grupo = 1;
        Renderer dibujo;
        float revisar;

        void Awake()
        {
            dibujo = GetComponent<Renderer>();
            dibujo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;      // pegadas al muro: su sombra no se nota y cuesta
        }

        void Update()
        {
            if ((revisar -= Time.deltaTime) > 0f) return;
            revisar = 0.25f;
            // solo las del salón donde está, o las que alcanza a ver desde el pasillo: las demás están atrás de un muro
            var sala = GestorZonas.I != null ? GestorZonas.I.SalaActual?.id : null;
            bool cerca = sala == "salon_" + grupo || (GestorZonas.I == null || !GestorZonas.I.EnInterior) && (ControladorPrimeraPersona.I.transform.position - transform.position).sqrMagnitude < 121f;
            bool hay = cerca && Grupos.EnLaEscuela(grupo);
            if (dibujo.enabled != hay) dibujo.enabled = hay;
        }
    }
}
