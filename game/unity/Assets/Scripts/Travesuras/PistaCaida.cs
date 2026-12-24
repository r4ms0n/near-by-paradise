using UnityEngine;

namespace Nbp
{
    /// <summary>Algo de quien juega que se cayó junto a la maldad. Si no lo recoge antes de que la descubran, sabrán de quién es.</summary>
    public class PistaCaida : Interactuable
    {
        public Trampa Trampa { get; private set; }

        public static string Cosa(string quien) => quien switch { "miranda" => "tu labial", "yunina" => "un botón de tu bata", "diana" => "tu servilleta con migajas", _ => "tu liga del pelo" };

        static (PrimitiveType forma, Vector3 tam, Color color) Forma(string quien) => quien switch
        {
            "miranda" => (PrimitiveType.Capsule, new Vector3(0.024f, 0.036f, 0.024f), new Color(0.72f, 0.12f, 0.16f)),
            "yunina" => (PrimitiveType.Cylinder, new Vector3(0.034f, 0.005f, 0.034f), new Color(0.90f, 0.50f, 0.18f)),
            "diana" => (PrimitiveType.Cube, new Vector3(0.10f, 0.008f, 0.10f), new Color(0.95f, 0.93f, 0.88f)),
            _ => (PrimitiveType.Cylinder, new Vector3(0.055f, 0.007f, 0.055f), new Color(0.16f, 0.50f, 0.32f)),
        };

        public static PistaCaida Crear(Trampa t)
        {
            var (forma, tam, color) = Forma(Cuenta.Quien);
            var go = new GameObject("pista_caida");
            go.transform.position = t.cayo;
            var d = GameObject.CreatePrimitive(forma);
            Destroy(d.GetComponent<Collider>());
            d.transform.SetParent(go.transform, false);
            d.transform.localScale = tam;
            d.transform.localPosition = Vector3.up * 0.014f;
            if (forma == PrimitiveType.Capsule) d.transform.localRotation = Quaternion.Euler(0, 30f, 90f);
            var r = d.GetComponent<Renderer>();
            r.sharedMaterial = Cuerpo.I.materiales.trozo;
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", color);
            r.SetPropertyBlock(b);
            var c = go.AddComponent<BoxCollider>();
            c.isTrigger = true;
            c.center = new Vector3(0, 0.05f, 0);
            c.size = new Vector3(0.24f, 0.12f, 0.24f);
            var p = go.AddComponent<PistaCaida>();
            p.Trampa = t;
            return p;
        }

        public override string Accion => $"Recoger {Cosa(Cuenta.Quien)}";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            Trampa.pista = false;
            VidaMaestra.I.Guardar();
            Hud.I?.Aviso($"Era {Cosa(Cuenta.Quien)}. De la que te salvaste.", 3f);
            Debug.Log($"[NBP] pista: la recogió ({Trampa.Clave})");
            Destroy(gameObject);
        }
    }
}
