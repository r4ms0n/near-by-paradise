using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El mundo termina en las casas: dos calles y dos callejones. Todo el borde tiene pared; esto es por si la maestra se cuela o se cae:
    /// la regresa al último lugar donde estuvo bien.
    /// </summary>
    public class LimiteMapa : MonoBehaviour
    {
        public RectZona mapa;
        public int Regresos { get; private set; }
        Vector3 bien;
        float revisar;

        public static bool Adentro(RectZona mapa, Vector3 p) => p.y > -4f && mapa.Contiene(new Vector2(p.x, p.z));

        void Update()
        {
            revisar -= Time.deltaTime;
            var m = ControladorPrimeraPersona.I;
            if (revisar > 0f || m == null) return;
            revisar = 0.5f;
            var p = m.transform.position;
            if (Adentro(mapa, p) || Pozo.I != null && Pozo.I.Dentro(p) && p.y > -Pozo.I.hondo - 2f) { if (bien == default || m.GetComponent<CharacterController>().isGrounded) bien = p; return; }
            if (bien == default) return;
            Regresos++;
            Debug.Log($"[NBP] mapa: se salió en {p:F1} y regresó a {bien:F1}");
            m.Teleportar(bien + Vector3.up * 0.05f, bien + m.transform.forward + Vector3.up * m.altoOjos);
        }
    }
}
