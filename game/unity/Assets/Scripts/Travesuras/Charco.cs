using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Evidencia de la travesura: crece mientras el grifo está abierto, moja los zapatos (huellas)
    /// y se limpia tocándolo varias veces. Limpiar aunque nadie te haya visto da una estrella.
    /// </summary>
    public class Charco : Interactuable
    {
        public static Charco I { get; private set; }

        float tamano;   // 0..1
        public bool Existe => tamano > 0.04f;
        public float Radio => Mathf.Lerp(0.25f, 1.7f, tamano);

        public static Charco Crear(Vector3 punto, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "charco";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = punto;
            go.GetComponent<Renderer>().sharedMaterial = material;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;               // se camina encima, pero la mira sí lo detecta
            col.size = new Vector3(1f, 60f, 1f);   // mismo ancho que el charco, ~15 cm de alto para apuntarle
            var c = go.AddComponent<Charco>();
            I = c;
            c.Actualizar();
            return c;
        }

        public void Crecer(float cuanto)
        {
            tamano = Mathf.Min(1f, tamano + cuanto);
            Actualizar();
        }

        public override bool Disponible => Existe;
        public override string Accion => "Limpiar el charco";

        public override Gesto Gesto => Gesto.Frotar;

        public override void Usar(Manos manos)
        {
            tamano = Mathf.Max(0f, tamano - 0.34f);
            Actualizar();
            if (Existe) { Hud.I.Aviso("Sigue limpiando…"); return; }
            tamano = 0;
            Actualizar();
            VidaMaestra.I?.Limpio();
            if (Consecuencias.Cumplir(Consecuencias.Charco)) Ivette.I?.Decir("ivette-charco");
            else
            {
                Consecuencias.GanarEstrella();
                Hud.I.Aviso("Nadie te vio, pero limpiaste. ¡Una estrella por responsable!");
            }
        }

        void Actualizar()
        {
            bool visible = tamano > 0.001f;
            GetComponent<Renderer>().enabled = visible;
            GetComponent<Collider>().enabled = Existe;
            float r = Radio * 2f;
            transform.localScale = new Vector3(r, 0.0025f, r * 0.8f);
        }

        void Update()
        {
            if (!Existe || ControladorPrimeraPersona.I == null) return;
            if (ControladorPrimeraPersona.I.DistanciaA(transform.position) < Radio * 0.9f)
                Huellas.I?.Mojar();
        }
    }
}
