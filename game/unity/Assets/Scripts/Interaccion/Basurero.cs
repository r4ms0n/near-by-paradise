using UnityEngine;

namespace Nbp
{
    /// <summary>Bote de basura: el papel que cae o se echa adentro queda en su lugar. Conforme se llena, asoma el papel.</summary>
    public class Basurero : Interactuable, IRecibePapel
    {
        public static int TotalTirado { get; private set; }

        [Tooltip("Radio de la boca del bote")]
        public float radio = 0.12f;
        [Tooltip("Con tapa (los del patio): lo que cae adentro ya no se ve")]
        public bool cerrado;

        float ultimoAviso = -99f, contenido;
        MeshFilter relleno;

        public override bool Disponible => false;      // solo sirve para echarle papel
        public override string Accion => null;
        public override void Usar(Manos manos) { }
        public string AccionPapel => "Tirarlo al bote";

        public void Recibir(PedazoPapel papel)
        {
            if (Manos.I != null && Manos.I.Cargando == papel.Agarrable) Manos.I.Soltar();
            Asomar(papel);
            papel.Desaparecer(porLaMaestra: true);
            TotalTirado++;
            if (Time.time - ultimoAviso > 4f) { ultimoAviso = Time.time; Hud.I?.Aviso("A la basura. ¡Muy bien!", 2f); }
            Debug.Log($"[NBP] mueble: papel a la basura ({TotalTirado})");
        }

        void OnTriggerEnter(Collider c)
        {
            var p = c.attachedRigidbody != null ? c.attachedRigidbody.GetComponent<PedazoPapel>() : null;
            if (p != null && (Manos.I == null || Manos.I.Cargando != p.Agarrable)) Recibir(p);
        }

        void Asomar(PedazoPapel p)
        {
            if (cerrado) return;
            contenido += p.Registro.largo;
            if (relleno == null)
            {
                relleno = new GameObject("papel_en_el_bote", typeof(MeshFilter), typeof(MeshRenderer)).GetComponent<MeshFilter>();
                relleno.transform.SetParent(transform, false);
                relleno.sharedMesh = new Mesh { name = "relleno" };
            }
            float largo = Mathf.Min(1.2f + contenido * 0.4f, 4f);
            CintaPapel.Malla(relleno.sharedMesh, CintaPapel.Monton(largo, 11));
            relleno.GetComponent<MeshRenderer>().sharedMaterial = p.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            relleno.transform.localScale = Vector3.one * (radio * 0.85f / CintaPapel.RadioMonton(largo));
            relleno.transform.localPosition = Vector3.down * Mathf.Lerp(radio * 1.3f, radio * 0.35f, contenido / 8f);
        }

        void OnDestroy()
        {
            if (relleno != null) Destroy(relleno.sharedMesh);
        }
    }
}
