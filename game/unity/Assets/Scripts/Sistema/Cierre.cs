using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// A qué hora se cierra cada cosa (sin escena, para probarlo). A las 17:00 la reja y las puertas principales; a las 19:30 la vigilanta apaga
    /// todo y echa llave. Por dentro siempre se puede salir: nadie se queda encerrada.
    /// </summary>
    public static class Cierre
    {
        public const float Reja = 17f, Llave = 19.5f, Abre = 7.5f;

        public static bool RejaCerrada(float hora) => hora >= Reja || hora < Abre;
        public static bool ConLlave(float hora) => hora >= Llave || hora < Abre;

        static float Hora => CicloDiaNoche.I != null && CicloDiaNoche.I.Reloj != null ? CicloDiaNoche.I.Reloj.Hora : 12f;
        public static bool RejaAhora => RejaCerrada(Hora);
        public static bool LlaveAhora => ConLlave(Hora);

        static readonly string[] Principales = { "puerta_salon_", "puerta_entrada_", "puerta_direccion", "puerta_junta", "puerta_audiovisual", "puerta_intendencia", "puerta_cafeteria", "puerta_alberca", "puerta_ninos", "puerta_ninas", "puerta_maestras", "puerta_banos_", "puerta_maquinas" };
        public static bool Principal(string nombre) { foreach (var p in Principales) if (nombre.StartsWith(p)) return true; return false; }
    }

    /// <summary>La reja de la calle. Abierta todo el día; cierra a las 17:00. Desde afuera ya no se entra hasta mañana, pero se puede ir a su casa.</summary>
    public class Reja : Puerta
    {
        bool cerrada;

        static bool Afuera => ControladorPrimeraPersona.I.transform.position.z < -28f;
        public override bool Disponible => Cierre.RejaAhora;
        public override string Accion => Abierta ? "Cerrar la reja" : Afuera ? "Irte a tu casa" : "Abrir la reja";
        public override Gesto Gesto => !Abierta && Afuera ? Gesto.Ninguno : Gesto.AbrirPuerta;
        protected override Vector3? Manija => null;

        public override void Usar(Manos manos)
        {
            if (!Abierta && Afuera) { VidaMaestra.I.Dormir(); return; }
            base.Usar(manos);
        }

        protected override void Update()
        {
            base.Update();
            bool toca = Cierre.RejaAhora;
            if (toca == cerrada) return;
            cerrada = toca;
            if (toca) Cerrar(); else Abrir();
        }
    }
}
