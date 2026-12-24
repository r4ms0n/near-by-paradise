using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La llave de la caja roja de la alberca. La presta la directora, solo a la maestra que está nadando con su grupo (o está por empezar), y
    /// se la regresan al acabar la hora de natación.
    /// </summary>
    public static class LlaveEmergencia
    {
        /// Se puede pedir desde media hora antes: hay que alcanzar a llegar con ella a la alberca.
        public const float Antes = 0.5f;

        static int dia;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => dia = 0;

        public static bool Toca(int grupo, float hora, bool finDeSemana) =>
            Agenda.Ninos(grupo, hora, finDeSemana) == "alberca" || Agenda.Ninos(grupo, hora + Antes, finDeSemana) == "alberca";

        static RelojJuego Reloj => CicloDiaNoche.I != null ? CicloDiaNoche.I.Reloj : null;
        public static bool TocaAhora => Reloj is { } r && Toca(Cuenta.Grupo, r.Hora, r.FinDeSemana);
        public static bool Trae => Reloj is { } r && dia == r.Dia && TocaAhora;
        public static void Tomar() => dia = Reloj.Dia;
        public static void Devolver() => dia = 0;
    }

    /// <summary>El registro de lámina gris que la tapa: por fuera dice «Filtro 2». Abre sin llave.</summary>
    public class PuertaRegistro : Puerta
    {
        public override string Accion => Abierta ? "Cerrar el registro" : "Abrir el registro gris";
        protected override Vector3? Manija => null;
        protected override AudioClip RuidoAlMoverse => Sonidos.PuertaDeMueble();
        protected override AudioClip RuidoAlCerrar => Sonidos.PuertaDeMueble();
    }

    /// <summary>La puertita de la caja roja: solo abre con su llave. Cerrarla no necesita nada.</summary>
    public class CajaEmergencia : Puerta
    {
        public override string Accion => Abierta ? "Cerrar la caja" : LlaveEmergencia.Trae ? "Abrir con la llave" : "Abrir la caja roja";
        public override Gesto Gesto => Abierta ? Gesto.Empujar : Gesto.Girar;
        protected override Vector3? Manija => null;
        protected override AudioClip RuidoAlMoverse => Sonidos.PuertaDeMueble();
        protected override AudioClip RuidoAlCerrar => Sonidos.PuertaDeMueble();

        public override void Usar(Manos manos)
        {
            if (Abierta || LlaveEmergencia.Trae) { base.Usar(manos); return; }
            AudioSource.PlayClipAtPoint(Sonidos.Candado(), transform.position, 0.6f);
            Hud.I?.Aviso("Tiene chapa. La llave se pide en dirección, y solo se la prestan a la maestra que está nadando con su grupo.", 5f);
            Debug.Log("[NBP] emergencia: sin llave");
        }
    }

    /// <summary>El botón de adentro. Suena en toda la alberca, todos salen y el agua se va por el fondo mientras dura la sirena. De broma es queja segura.</summary>
    public class BotonEmergencia : Interactuable
    {
        /// Segundos de sirena: lo que tarda en irse toda el agua.
        public const float Dura = 16f;
        public static int Toques { get; private set; }

        public CajaEmergencia caja;
        Vector3 quieto;
        AudioSource sirena;
        float suenaHasta;

        public bool Sonando => Time.time < suenaHasta;
        public override bool Disponible => caja.Abierta && !Sonando;
        public override string Accion => "Tocar la emergencia";
        public override Gesto Gesto => Gesto.Presionar;
        public override Vector3? PuntoGesto => transform.position;

        void Awake() => quieto = transform.localPosition;

        public override void Usar(Manos manos)
        {
            suenaHasta = Time.time + Dura;
            Toques++;
            if (sirena == null)
            {
                sirena = gameObject.AddComponent<AudioSource>();
                sirena.clip = Sonidos.Emergencia();
                sirena.loop = true;
                sirena.spatialBlend = 0.6f;
                sirena.rolloffMode = AudioRolloffMode.Linear;
                sirena.minDistance = 5f;
                sirena.maxDistance = 90f;
            }
            StartCoroutine(Sonar());
            CuartoDeMaquinas.I.VaciarAlberca(2.5f, Dura - 3f);          // primero salen los niños
            bool habia = Grupos.I != null && Grupos.I.SacarDelAgua(Dura + 25f);
            Hud.I?.Aviso(habia ? "¡EMERGENCIA! Todos fuera: se está vaciando la alberca." : "¡EMERGENCIA! …y no hay nadie nadando.", 4f);
            GestorTravesuras.I?.Reportar(new EventoTravesura { nombre = "la alarma de la alberca", posicion = transform.position, ruido = 1f, visibilidad = 1f });
            Debug.Log($"[NBP] emergencia: sonó · había niños en el agua {habia}");
        }

        IEnumerator Sonar()
        {
            var hundido = quieto + transform.parent.InverseTransformVector(Vector3.right * 0.012f);
            transform.localPosition = hundido;
            sirena.Play();
            yield return new WaitForSeconds(Dura);
            sirena.Stop();
            transform.localPosition = quieto;
            Quejas.Levantar(Motivo.Broma, "la alberca", "");
        }
    }
}
