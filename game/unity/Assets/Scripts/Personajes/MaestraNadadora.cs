using System.Collections;
using System.Linq;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La maestra del grupo 1 dando natación, ya con su traje deportivo. Llega vestida, se cambia en el vestidor de maestras y de ahí sale: pone
    /// a calentar a los niños, se mete con ellos, los acompaña con la tabla, los detiene al flotar y nada con ellos. Si la que juega es ella, no aparece.
    /// </summary>
    public class MaestraNadadora : Personaje
    {
        public static MaestraNadadora I { get; private set; }
        const int Grupo = 1;
        public Color traje = new(0.10f, 0.42f, 0.50f);

        Renderer[] cuerpo;
        Collider bulto;
        Companera suya;
        FaseClase hace;
        bool seVe = true, adentro, sostiene;
        float inclina, rumbo, callada;
        Vector3 cad;
        Estilo estilo;
        /// Está fuera del vestidor, con su grupo.
        public bool Dando { get; private set; }
        public bool Mojada => adentro;

        protected override string Nombre => Cuenta.NombreDe(Grupo);
        protected override string Raiz => "companera";
        protected override string Voz(string id) => id.Replace("companera", Cuenta.Ids[Grupo - 1]);
        protected override string SituacionPedo => "companera-pedo";
        protected override string SituacionManos => "companera-manos";
        static readonly Andares Modo = new() { zancada = 0.95f, braceo = 1f, codo = 8f, inclina = 3f, hombros = 5f, mira = 14f, inquieta = 1.2f, ademanes = new Ademan[0] };
        protected override Andares Paso => Modo;
        protected override Estilo Nada => estilo;
        protected override bool SinPose => !seVe;

        protected override void Awake()
        {
            I = this;
            base.Awake();
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.tipo == TipoTravesura.Necesidad) Acusar(e.posicion, "companera-vio"); };
            cuerpo = GetComponentsInChildren<Renderer>(true);
            bulto = GetComponent<Collider>();
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", traje);
            foreach (var r in cuerpo) if (r.sharedMaterial != null && r.sharedMaterial.name.EndsWith(".traje")) r.SetPropertyBlock(b);
            Mostrar(false);
        }

        void OnDestroy() { if (I == this) I = null; }

        void Mostrar(bool si)
        {
            if (seVe == si) return;
            seVe = si;
            foreach (var r in cuerpo) r.enabled = si;
            bulto.enabled = testigo.enabled = si;
        }

        static ClaseNatacion Clase => ClaseNatacion.I;
        static readonly Vector3 Vestidor = new(10.9f, 0.03f, 15.17f), Puerta_ = new(13.5f, 0.03f, 15.17f), Paso_ = new(17.5f, 0.03f, 16.6f);

        protected override void Update()
        {
            base.Update();
            if (suya == null) suya = Companera.Todas.FirstOrDefault(c => c != null && c.grupo == Grupo);
            bool toca = !ClaseNatacion.LaDaElla && Cuenta.Elegida && Clase != null && suya != null && suya.En == "alberca" && suya.EnSuLugar && PlanNatacion.HoraDeMaestra(CicloDiaNoche.I.Reloj.Hora, CicloDiaNoche.I.Reloj.FinDeSemana);
            if (toca && !Dando) { Dando = true; hace = FaseClase.Ninguna; Entrar(); }
            else if (Dando && Clase == null) { StopAllCoroutines(); rutina = null; Dando = adentro = false; estilo = Estilo.Ninguno; }        // se descargó la alberca: nadie la ve
            Mostrar(Dando && SePuedeVer(transform.position, 45f));
            if (!Dando || rutina != null) return;
            if (!toca) { rutina = StartCoroutine(Irse()); return; }
            rutina = StartCoroutine(!ClaseNatacion.HayAgua ? SinAgua() : Dar(ClaseNatacion.Fase));
        }

        /// Si la clase ya va empezada, aparece donde le toca; si no, sale del vestidor.
        void Entrar()
        {
            estilo = Estilo.Ninguno;
            inclina = 0f;
            transform.rotation = Quaternion.identity;
            adentro = PlanNatacion.Mojados(ClaseNatacion.Fase) && ClaseNatacion.HayAgua;
            transform.position = adentro ? EnAgua(Clase.PieDeEscalones - 2f) : ClaseNatacion.Fase is FaseClase.Preparar or FaseClase.Ninguna ? Vestidor : Clase.FrenteALaFila;
            Debug.Log($"[NBP] {Nombre}: da natación con su traje · {CicloDiaNoche.I.Reloj.Texto}");
        }

        float Z => Clase.ZCarril(ClaseNatacion.CarrilMaestra) + 0.42f;
        Vector3 EnAgua(float x) => new(x, Clase.Piso(x), Z);

        void Decirlo(string situacion, float pausa = 5.5f)
        {
            if (Time.time < callada || !SeOyeLejos) return;
            callada = Time.time + pausa;
            Decir(situacion);
        }

        /// En la nave hay eco y ella habla fuerte: se le oye desde más lejos que en un salón.
        bool SeOyeLejos => jugador != null && Vector3.Distance(jugador.position, transform.position) < 22f;
        public override float Alcance => 22f;

        public void AdvertirDelPozo()
        {
            Voltear(Clase.puertaPozo.position, 4f);
            Decir("companera-pozo");
            callada = Time.time + 5f;
            Nino.Coro("ninos-pozo", transform.position, 30f, 3f);
        }

        public void Felicitar() { Voltear(jugador.position, 4f); Decir("companera-nado-bravo"); callada = Time.time + 5f; }

        IEnumerator Dar(FaseClase f)
        {
            bool nueva = f != hace;
            hace = f;
            switch (f)
            {
                case FaseClase.Ninguna:                                        // llegó antes que ellos: los espera en la orilla
                    if (Vector3.Distance(transform.position, Clase.FrenteALaFila) > 0.6f) yield return Caminar(new[] { Puerta_, Paso_, Clase.FrenteALaFila }, 1.45f, cerrarAlFinal: true);
                    yield return Encarar(Clase.FrenteALaFila + Vector3.back * 3f);
                    yield return new WaitForSeconds(0.5f);
                    break;
                case FaseClase.Preparar:
                    if (Vector3.Distance(transform.position, Clase.FrenteALaFila) > 0.6f) yield return Caminar(transform.position.x < 12.5f ? new[] { Puerta_, Paso_, Clase.FrenteALaFila } : new[] { Clase.FrenteALaFila }, 1.45f, cerrarAlFinal: true);
                    yield return Encarar(Clase.FrenteALaFila + Vector3.forward * 3f);
                    Decirlo("companera-nado-preparar", 0f);
                    yield return Un(3.4f);
                    estilo = Estilo.Calentar;                                   // les enseña cómo
                    yield return Un(4.2f);
                    estilo = Estilo.Ninguno;
                    if (Random.value < 0.6f) { Decir("companera-pozo"); Nino.Coro("ninos-pozo", transform.position, 30f, 3f); yield return Un(3.6f); }
                    break;
                case FaseClase.Entrar:
                    if (nueva) Decirlo(PlanNatacion.Situacion(f), 0f);
                    if (!adentro)
                    {
                        yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, Clase.FrenteALaFila.z + 1.65f), new Vector3(Clase.Andador, 0f, Z) }, 1.5f);
                        yield return Vadear(Clase.PieDeEscalones - 1.3f);
                        adentro = true;
                    }
                    yield return Encarar(transform.position + Vector3.right * 3f);
                    yield return Un(1.5f);
                    break;
                case FaseClase.Burbujas:
                    yield return Asegurar();
                    yield return Vadear(Clase.PieDeEscalones - 3.4f);
                    yield return Encarar(transform.position + Vector3.right * 3f);
                    Decirlo("companera-nado-burbujas", nueva ? 0f : 5f);
                    yield return Un(3.2f);
                    estilo = Estilo.Parado;
                    yield return Un(2.6f);
                    estilo = Estilo.Ninguno;
                    break;
                case FaseClase.Tabla:                                          // camina a la par de ellos, animándolos
                    yield return Asegurar();
                    Decirlo("companera-nado-tabla", nueva ? 0f : 4.5f);
                    yield return Vadear(Clase.PieDeEscalones - 6.6f);
                    Decirlo("companera-nado-tabla", 4.5f);
                    yield return Vadear(Clase.PieDeEscalones - 1.6f);
                    break;
                case FaseClase.Flotar:                                         // le pone las manos en la espalda al que tiene junto
                    yield return Asegurar();
                    yield return Vadear(Clase.PieDeEscalones - 2.9f);
                    Decirlo("companera-nado-flotar", nueva ? 0f : 5f);
                    yield return Encarar(transform.position + Vector3.back * 2f);
                    sostiene = true;
                    yield return Un(5f);
                    sostiene = false;
                    break;
                case FaseClase.Libre:
                    yield return Asegurar();
                    Decirlo("companera-nado-libre", 0f);
                    yield return Un(1.2f);
                    yield return Nadar(Clase.PieDeEscalones - 11f);
                    yield return Nadar(Clase.PieDeEscalones - 1.6f);
                    break;
                default:
                    Decirlo("companera-nado-salir", nueva ? 0f : 6f);
                    yield return Un(2f);
                    if (adentro) { yield return Vadear(Clase.Andador); adentro = false; yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, Clase.FrenteALaFila.z + 1.65f), Clase.FrenteALaFila }, 1.4f); }
                    yield return Encarar(Clase.FrenteALaFila + Vector3.forward * 3f);
                    yield return Un(1.5f);
                    break;
            }
            estilo = Estilo.Ninguno;
            sostiene = false;
            rutina = null;
        }

        /// Un rato de lo mismo, o hasta que cambie lo que toca.
        IEnumerator Un(float segundos)
        {
            for (float t = 0f; t < segundos && ClaseNatacion.Fase == hace && ClaseNatacion.HayAgua; t += Time.deltaTime) yield return null;
        }

        /// Por si se perdió la entrada (la pidieron muy rápido).
        IEnumerator Asegurar()
        {
            if (adentro) yield break;
            yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, transform.position.z), new Vector3(Clase.Andador, 0f, Z) }, 1.7f);
            yield return Vadear(Clase.PieDeEscalones - 1.3f);
            adentro = true;
        }

        /// Camina por los escalones y por el fondo, con el agua a la cintura: más despacio que en tierra.
        IEnumerator Vadear(float x)
        {
            float lado = Mathf.Sign(x - transform.position.x);
            yield return Encarar(transform.position + Vector3.right * lado);
            caminando = true;
            while ((x - transform.position.x) * lado > 0.04f && Clase != null)
            {
                var p = transform.position;
                float hondo = Mathf.Clamp01(-Clase.Piso(p.x));
                p.x += lado * Mathf.Lerp(1.15f, 0.62f, hondo) * Time.deltaTime;
                p.z = Mathf.MoveTowards(p.z, Z, 0.3f * Time.deltaTime);
                p.y = Clase.Piso(p.x);
                transform.position = p;
                if (hondo > 0.5f && Random.value < Time.deltaTime * 2.2f) Clase.Salpicar(p, 0.5f);
                yield return null;
            }
            caminando = false;
        }

        /// Crol de verdad: se acuesta, da brazadas y al llegar se vuelve a parar.
        IEnumerator Nadar(float x)
        {
            float lado = Mathf.Sign(x - transform.position.x);
            rumbo = lado > 0f ? 90f : 270f;
            yield return Encarar(transform.position + Vector3.right * lado);
            cad = transform.position + Vector3.up * AltoDeCadera;
            estilo = Estilo.Crol;
            float salpica = 0f;
            while (((x - cad.x) * lado > 0f || inclina > 1f) && Clase != null)
            {
                bool llego = (x - cad.x) * lado < 0.9f;
                inclina = Mathf.MoveTowards(inclina, llego ? 0f : Brazada.Inclina(Estilo.Crol), 85f * Time.deltaTime);
                if (llego && inclina < 25f) estilo = Estilo.Parado;
                float k = inclina / 81f;
                cad.x += lado * Mathf.Lerp(0.25f, 1.15f, k) * Time.deltaTime;
                cad.y = Mathf.Lerp(Clase.Piso(cad.x) + AltoDeCadera, Alberca.I.Nivel - 0.10f, Mathf.SmoothStep(0f, 1f, k)) + 0.015f * Mathf.Sin(Time.time * 5f) * k;
                PonerEnAgua(cad, rumbo, inclina);
                if (k > 0.7f && (salpica += Time.deltaTime) > 0.16f) { salpica = 0f; Clase.Salpicar(cad - Vector3.right * (lado * 0.85f), 1.1f); Clase.Salpicar(cad + new Vector3(lado * 0.75f, 0f, Random.Range(-0.3f, 0.3f)), 0.7f); }
                yield return null;
            }
            inclina = 0f;
            estilo = Estilo.Ninguno;
            transform.SetPositionAndRotation(new Vector3(cad.x, Clase != null ? Clase.Piso(cad.x) : 0.03f, cad.z), Quaternion.Euler(0f, rumbo + 180f, 0f));
        }

        protected override void DespuesDePosar()
        {
            if (!sostiene) return;
            var n = Nino.Todos.FirstOrDefault(x => x.Mojado && x.Carril == ClaseNatacion.CarrilMaestra);
            if (n == null || Vector3.Distance(n.Centro, transform.position + Vector3.up) > 1.2f) return;
            Alcanzar(true, n.Centro + new Vector3(0.12f, -0.09f, 0f), 1f);
            Alcanzar(false, n.Centro + new Vector3(-0.14f, -0.09f, 0f), 1f);
        }

        /// La alarma o la alberca vacía: afuera todos, y la clase se da en seco.
        IEnumerator SinAgua()
        {
            hace = FaseClase.Ninguna;
            if (adentro) { Decirlo("companera-nado-alarma", 0f); yield return Vadear(Clase.Andador); adentro = false; }
            var junto = new Vector3(14.6f, 0.03f, 37.0f);                      // frente a las gradas
            if (Vector3.Distance(transform.position, junto) > 1f)
                yield return Caminar(transform.position.x > Clase.Orilla ? new[] { new Vector3(Clase.Andador, 0f, 37.0f), junto } : new[] { new Vector3(Clase.Andador, 0f, Clase.FrenteALaFila.z + 1.65f), new Vector3(Clase.Andador, 0f, 37.0f), junto }, 1.6f);
            yield return Encarar(junto + Vector3.forward * 2f);
            Decirlo("companera-nado-seco", 9f);
            yield return new WaitForSeconds(3f);
            rutina = null;
        }

        /// Se acabó: regresa al vestidor a cambiarse. Mientras tanto la otra espera.
        IEnumerator Irse()
        {
            hace = FaseClase.Ninguna;
            if (adentro) { yield return Vadear(Clase.Andador); adentro = false; }
            if (SePuedeVer(transform.position, 30f))
            {
                var p = transform.position;
                if (p.z > 30f) yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, 37.0f), new Vector3(Clase.Andador, 0f, Clase.FrenteALaFila.z + 1.65f) }, 1.6f);
                yield return Caminar(new[] { Paso_, Puerta_, Vestidor }, 1.5f, cerrarAlFinal: true);
            }
            Dando = false;
            rutina = null;
        }
    }
}
