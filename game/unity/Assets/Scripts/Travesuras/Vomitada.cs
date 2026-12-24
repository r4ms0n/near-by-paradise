using UnityEngine;

namespace Nbp
{
    /// <summary>El charco que queda. La limpia quien juega (le pagan) o la intendenta en su turno. Nadie levanta queja: a cualquiera le pasa.</summary>
    public class Vomitada : Interactuable, IEvidencia
    {
        public static int Vivas { get; private set; }
        const int Tallones = 4;
        Mesh charco, grumos;
        int tallada;

        public Vector3 Punto => transform.position;
        public string Zona { get; private set; }
        public bool ALaVista => true;
        public bool Sucio => true;
        public Motivo? Queja => null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => Vivas = 0;

        public static Vomitada Crear(Vector3 donde)
        {
            if (Mancha.Superficie(new Ray(donde + Vector3.up * 1f, Vector3.down), 2f, out var h) && h.normal.y > 0.7f) donde = h.point;
            var go = new GameObject("vomitada");
            go.transform.SetPositionAndRotation(donde + Vector3.up * 0.005f, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
            var v = go.AddComponent<Vomitada>();
            v.Zona = GestorZonas.I.ZonaEn(donde);
            v.charco = new Mesh { name = "vomitada" };
            v.grumos = new Mesh { name = "grumos" };
            Necesidad.Charquito(v.charco);
            Necesidad.Pedazos(v.grumos, Random.Range(1, 1 << 20), false);
            v.Pieza(v.charco, Cuerpo.I.materiales.charquito, new Color(0.80f, 0.74f, 0.42f), new Vector3(1.15f, 1f, 0.95f));
            v.Pieza(v.grumos, Cuerpo.I.materiales.trozo, new Color(0.86f, 0.62f, 0.34f), new Vector3(0.85f, 0.35f, 0.85f));
            var c = go.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0, 0.06f, 0);
            c.size = new Vector3(0.5f, 0.14f, 0.5f);
            Vivas++;
            Evidencias.Agregar(v);
            return v;
        }

        void Pieza(Mesh m, Material material, Color color, Vector3 escala)
        {
            var go = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.localScale = escala;
            go.GetComponent<MeshFilter>().sharedMesh = m;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", color);
            r.SetPropertyBlock(b);
        }

        public override string Accion => "Limpiar";
        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, ++tallada / (float)Tallones);
            if (tallada < Tallones) { Hud.I?.Aviso("Respira por la boca… sigue limpiando.", 1.4f); return; }
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Zona, true);
            VidaMaestra.I?.Limpio();
            Destroy(gameObject);
        }

        public void Limpiar()
        {
            Evidencias.Quitar(this);
            Evidencias.Resuelta(Zona, false);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Vivas--;
            Evidencias.Quitar(this);
            if (charco != null) Destroy(charco);
            if (grumos != null) Destroy(grumos);
        }
    }
}
