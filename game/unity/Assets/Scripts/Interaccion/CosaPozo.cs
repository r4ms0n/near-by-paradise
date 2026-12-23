using UnityEngine;

namespace Nbp
{
    /// <summary>Golpear el barandal del pozo. Si se golpea varias veces seguidas, contesta a todas juntas.</summary>
    public class GolpearBarandal : Interactuable
    {
        int seguidos;
        float ultimo = -9f;

        public override string Accion => "Golpear el barandal";
        public override Gesto Gesto => Gesto.Empujar;

        public override void Usar(Manos manos)
        {
            seguidos++;
            ultimo = Time.time;
            AudioSource.PlayClipAtPoint(Sonidos.Golpazo(), transform.position, 0.45f);
        }

        void Update()
        {
            if (seguidos == 0 || Time.time - ultimo < 1.1f) return;
            Pozo.I?.Golpear(Mathf.Min(seguidos, 6));
            seguidos = 0;
        }
    }

    /// <summary>La placa de bronce del fondo.</summary>
    public class PlacaPozo : Interactuable
    {
        public override string Accion => "Leer la placa";
        public override Gesto Gesto => Gesto.Presionar;

        public override void Usar(Manos manos)
        {
            Hud.I?.Aviso("«A 15 metros. 1987. El plano decía que aquí se acababa.»", 6f);
            Secretos.Encontrar(Secretos.Placa);
        }
    }

    /// <summary>La puerta de la barda: por fuera pide la credencial de buceo; por dentro siempre abre.</summary>
    public class PuertaPozo : Puerta
    {
        public Renderer foco;
        MaterialPropertyBlock bloque;
        float parpadea;

        static bool Trae => VidaMaestra.I != null && VidaMaestra.I.Expediente.credencial;
        bool PorDentro => ControladorPrimeraPersona.I != null && ControladorPrimeraPersona.I.transform.position.x < transform.position.x - 0.05f;

        public override string Accion => Abierta || PorDentro ? base.Accion : Trae ? "Pasar la credencial" : "Abrir el pozo";
        public override Gesto Gesto => Abierta || PorDentro ? base.Gesto : Gesto.Presionar;

        public override void Usar(Manos manos)
        {
            if (Abierta || PorDentro) { base.Usar(manos); return; }
            parpadea = Time.time + 1.6f;
            if (Trae)
            {
                AudioSource.PlayClipAtPoint(Sonidos.Tecla(), transform.position, 0.7f);
                base.Usar(manos);
                return;
            }
            AudioSource.PlayClipAtPoint(Sonidos.ClaveMal(), transform.position, 0.6f);
            Hud.I?.Aviso("Acceso restringido: pase su credencial de buceo. La directora dice que ya no se hacen, pero alguien dejó una por ahí.", 5.5f);
            Debug.Log("[NBP] pozo: sin credencial");
        }

        protected override void Update()
        {
            base.Update();
            if (foco == null) return;
            bloque ??= new MaterialPropertyBlock();
            bool verde = Trae && (Abierta || Time.time < parpadea);
            float late = Time.time < parpadea && !Trae ? Mathf.PingPong(Time.time * 8f, 1f) : 1f;
            var c = (verde ? new Color(0.25f, 1f, 0.45f) : new Color(1f, 0.2f, 0.14f)) * late;
            bloque.SetColor("_BaseColor", c);
            bloque.SetColor("_EmissionColor", c * 2f);
            foco.SetPropertyBlock(bloque);
        }
    }

    /// <summary>La credencial. Se queda en su expediente para siempre.</summary>
    public class Credencial : Interactuable
    {
        public override string Accion => "Tomar la credencial";
        public override Gesto Gesto => Gesto.Tomar;

        void Start() => Revisar();
        void Revisar() { if (VidaMaestra.I != null && VidaMaestra.I.Expediente.credencial) gameObject.SetActive(false); }

        public override void Usar(Manos manos)
        {
            VidaMaestra.I.Expediente.credencial = true;
            AudioSource.PlayClipAtPoint(Sonidos.Tecla(), transform.position, 0.6f);
            Hud.I?.Aviso("Credencial de buceo · 1987. La foto está raspada. Con esto se abre la puerta del pozo.", 5.5f);
            Secretos.Encontrar(Secretos.Credencial);
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Escalera marina del pozo. Agarrada, la palanca sube y baja; arriba de todo sale sola y abajo se suelta al tocar el fondo. Sirve igual con agua.
    /// </summary>
    public class EscaleraMarina : Interactuable
    {
        public static EscaleraMarina En { get; private set; }
        const float Rapidez = 1.15f;

        public Transform salida;
        public float fondo = -15f;
        float y, pasos;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() => En = null;
        void OnDestroy() { if (En == this) En = null; }

        public override string Accion => En == this ? "Soltarte de la escalera" : ControladorPrimeraPersona.I.transform.position.y > -0.5f ? "Bajar por la escalera" : "Agarrarte de la escalera";
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            if (En == this) { Soltar(); return; }
            var m = ControladorPrimeraPersona.I;
            y = Mathf.Clamp(m.transform.position.y, fondo + 0.06f, -0.95f);
            m.Teleportar(Lugar, new Vector3(transform.position.x, Lugar.y + m.altoOjos - 0.25f, transform.position.z));
            En = this;
            Hud.I?.Aviso("Palanca arriba: subes. Palanca abajo: bajas.", 3f);
        }

        Vector3 Lugar => new(transform.position.x + 0.44f, y, transform.position.z);

        public static void Soltar() { En = null; }

        /// Lo llama el control en lugar de caminar.
        public void Mover(float palanca, CharacterController cc)
        {
            float antes = y;
            y += Mathf.Clamp(palanca, -1f, 1f) * Rapidez * Time.deltaTime;
            pasos += Mathf.Abs(y - antes);
            if (pasos > 0.30f) { pasos = 0f; AudioSource.PlayClipAtPoint(Sonidos.Golpazo(), Lugar + Vector3.up, 0.07f); }
            if (y > -0.35f)
            {
                En = null;
                ControladorPrimeraPersona.I.Teleportar(salida.position, salida.position + new Vector3(-1f, 1.3f, 0f));
                return;
            }
            if (y <= fondo + 0.05f) { y = fondo + 0.05f; if (palanca < -0.2f) En = null; }
            cc.enabled = false;
            cc.transform.position = Lugar;
            cc.enabled = true;
        }
    }
}
