using UnityEngine;

namespace Nbp
{
    /// <summary>La foto del personal, colgada en dirección. Si alguien traía algo pegado, ahí se queda todo el ciclo.</summary>
    public class FotoPersonal : Interactuable
    {
        GameObject mancha;
        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
        public override string Accion => "Ver la foto";
        public override Gesto Gesto => Gesto.Ninguno;

        void Update()
        {
            if (mancha != null || E == null || E.foto == 0) return;
            mancha = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(mancha.GetComponent<Collider>());
            mancha.transform.SetParent(transform, false);
            mancha.transform.localScale = new Vector3(0.004f, 0.026f, 0.034f);
            mancha.GetComponent<Renderer>().sharedMaterial = Cuerpo.I.materiales.trozo;
        }

        public override void Usar(Manos manos) => Hud.I?.Aviso(E.foto == 0 ? "Todas sonriendo. Una salió volteada." : $"Todas sonriendo… y {Cuenta.NombreDe(E.foto)} de espaldas, con ESO pegado. Ahí se queda todo el ciclo.", 4.5f);
    }
}
