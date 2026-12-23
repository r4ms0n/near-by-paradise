using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Un niño del kinder (inventado), siempre con el uniforme o con el traje de natación completo. Los reparte Grupos: se sienta en su silla,
    /// nada en lo bajo, corre en el recreo o sigue a su maestra en fila. Mientras haya uno cerca no se puede hacer ninguna travesura del cuerpo.
    /// </summary>
    public class Nino : Personaje
    {
        public enum Modo { Guardado, Sentado, DePie, Jugando, Nadando, Fila, SeVa }

        public static readonly List<Nino> Todos = new();
        static readonly string[] Nombres = { "Sofi", "Leo", "Vale", "Iker", "Mía", "Beto", "Ana Lu", "Dani", "Regi", "Hugo", "Lía", "Toño", "Ximena", "Gael", "Pau", "Emi", "Santi", "Romi", "Teo", "Isa" };
        static float callados;

        public int numero;
        [Tooltip("Los dos de su malla: el opaco y el recortado (pelo, cejas y pestañas)")]
        public Material[] uniforme, natacion;

        public Modo Estado { get; private set; } = Modo.Guardado;
        /// «sala/grupo» donde lo pusieron.
        public string Lugar { get; private set; }

        Renderer cuerpo;
        Collider bulto;
        float asiento = 0.41f, nivel, desfase, nuevo, mirar;
        RectZona campo;
        Vector3 meta, base_;

        protected override string Nombre => Nombres[numero % Nombres.Length];
        /// Cada niño a su modo: unos brincan más, otros mueven más los brazos o se distraen. Ninguno se está quieto.
        Andares modo;
        protected override Andares Paso => modo ??= new Andares
        {
            zancada = 0.92f + 0.05f * (numero * 7 % 5), braceo = 1.05f + 0.12f * (numero * 3 % 5), codo = 5f + numero * 5 % 6, hombros = 6f + numero * 11 % 5, inclina = 2f + numero % 4,
            levanta = 1f + 0.06f * (numero * 13 % 5), mira = 12f + 5f * (numero * 17 % 5), peso = 0.012f, inquieta = 1.8f + 0.3f * (numero % 4), ademanes = new Ademan[0],
        };
        protected override float Pataleo => Estado == Modo.Nadando ? 1.05f : 0f;
        protected override string Raiz => "ninos";
        protected override string SituacionPedo => "ninos-pedo";
        protected override string SituacionManos => "ninos-manos";
        protected override bool Sentada => Estado == Modo.Sentado;
        /// Sentados casi no se mueven: les toca un cuadro sí y uno no.
        protected override bool SinPose => !cuerpo.enabled || !cuerpo.isVisible && Time.time > nuevo || Estado == Modo.Sentado && Time.time > nuevo && (Time.frameCount + numero) % 2 == 0;
        protected override float AlturaCadera => asiento / transform.localScale.y;
        protected override float BrazoOcupado => 0f;

        protected override void Awake()
        {
            Todos.RemoveAll(n => n == null);
            Todos.Add(this);
            base.Awake();
            cuerpo = GetComponentInChildren<SkinnedMeshRenderer>(true);
            bulto = GetComponent<Collider>();
            desfase = numero * 1.7f;
            testigo.AlDetectar = (d, e) => { if (d == Deteccion.Visto && e.sucio) Hablar("ninos-vio", 12f); };
            Guardar();
        }

        void OnDestroy() => Todos.Remove(this);

        /// ¿Hay algún niño a la vista cerca de ese punto?
        public static bool Cerca(Vector3 punto, float radio)
        {
            foreach (var n in Todos) if (n != null && n.Estado != Modo.Guardado && Vector3.Distance(n.transform.position, punto) < radio) return true;
            return false;
        }

        /// Solo habla uno a la vez: con veinte en el patio, si no, no se entendería nada.
        void Hablar(string situacion, float pausa = 6f)
        {
            if (Time.time < callados || !SeOye) return;
            callados = Time.time + pausa;
            Decir(situacion);
        }

        public override void NotarOlor(Vector3 donde, bool porLaToalla) { Voltear(donde, 4f); Hablar("ninos-olor"); }

        public void Guardar()
        {
            Parar();
            Estado = Modo.Guardado;
            Lugar = null;
            cuerpo.enabled = bulto.enabled = testigo.enabled = false;
        }

        void Parar()
        {
            StopAllCoroutines();
            rutina = null;
            caminando = false;
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        }

        void Aparecer(string lugar, Modo modo, Vector3 donde, float mira, bool alAgua = false)
        {
            Parar();
            Lugar = lugar;
            Estado = modo;
            transform.SetPositionAndRotation(donde, Quaternion.Euler(0, mira + 180f, 0));       // el modelo ve hacia su -z
            cuerpo.sharedMaterials = alAgua ? natacion : uniforme;
            cuerpo.enabled = bulto.enabled = testigo.enabled = SePuedeVer(donde, 40f);
            nuevo = Time.time + 1f;                                   // que alcance a tomar su pose aunque nadie lo vea
        }

        public void Sentar(string lugar, Asiento silla, bool alAgua = false)
        {
            // el piso de abajo: en las gradas la silla está más alta que los pies
            float y = silla.transform.position.y;
            asiento = 0.41f;
            Aparecer(lugar, Modo.Sentado, new Vector3(silla.transform.position.x, y - 0.335f, silla.transform.position.z), silla.giro, alAgua);
        }

        public void Pararse(string lugar, Vector3 donde, float mira) => Aparecer(lugar, Modo.DePie, donde, mira);

        public void Nadar(string lugar, Vector3 donde, float superficie)
        {
            Aparecer(lugar, Modo.Nadando, donde, Random.Range(0f, 360f), alAgua: true);
            nivel = superficie;
            base_ = donde;
            meta = donde;
        }

        public void Jugar(string lugar, Vector3 donde, RectZona donde_)
        {
            Aparecer(lugar, Modo.Jugando, donde, Random.Range(0f, 360f));
            campo = donde_;
            rutina = StartCoroutine(Correr());
        }

        public void Formarse(string lugar)
        {
            if (Estado == Modo.Guardado) return;
            var donde = transform.position;
            float mira = transform.eulerAngles.y + 180f;
            Aparecer(lugar, Modo.Fila, new Vector3(donde.x, 0.03f, donde.z), mira);
            meta = transform.position;
        }

        /// En la fila: a dónde le toca ir ahora.
        public void Seguir(Vector3 punto) => meta = punto;

        /// Camina por esos puntos y desaparece (salió por la reja, o por la puerta del salón).
        public void Irse(IEnumerable<Vector3> por, float espera)
        {
            Parar();
            Estado = Modo.SeVa;
            transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
            rutina = StartCoroutine(Salir(por, espera));
        }

        /// Sale del agua por los escalones del lado bajo (orilla = x donde acaban) y se queda parado afuera, viendo a la alberca.
        public void SalirDelAgua(float orilla, float espera)
        {
            Parar();
            Estado = Modo.DePie;
            rutina = StartCoroutine(PorLosEscalones(orilla, espera));
        }

        IEnumerator PorLosEscalones(float orilla, float espera)
        {
            yield return new WaitForSeconds(espera);
            float hundido = transform.position.y;
            caminando = true;
            while (transform.position.x < orilla + 0.75f)
            {
                var p = transform.position;
                p.x += 1.15f * Time.deltaTime;
                p.y = Mathf.Lerp(hundido, 0.03f, Mathf.InverseLerp(orilla - 1.35f, orilla + 0.05f, p.x));
                transform.position = p;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Vector3.left), 300f * Time.deltaTime);      // el modelo ve hacia su -z
                yield return null;
            }
            caminando = false;
            float t = 0f;
            while ((t += Time.deltaTime) < 0.7f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Vector3.right), 300f * Time.deltaTime); yield return null; }
        }

        IEnumerator Salir(IEnumerable<Vector3> por, float espera)
        {
            yield return new WaitForSeconds(espera);
            yield return Caminar(por, 1.5f);
            Guardar();
        }

        /// Recreo: corre a algún lado, se detiene, voltea, y otra vez.
        IEnumerator Correr()
        {
            yield return new WaitForSeconds(desfase % 2f);
            while (true)
            {
                var p = transform.position;
                for (int k = 0; k < 6; k++)
                {
                    var q = new Vector3(p.x + Random.Range(-5f, 5f), p.y, p.z + Random.Range(-5f, 5f));
                    if (!campo.Contiene(new Vector2(q.x, q.z)) || !Rutas.HayLugar(q)) continue;
                    List<Vector3> camino = null;
                    yield return Rutas.BuscarPorPartes(p, q, Rutas.HayLugar, c => camino = c);
                    yield return Caminar(camino, Random.value < 0.6f ? Random.Range(2.0f, 2.6f) : 1.1f);
                    break;
                }
                if (Random.value < 0.25f) Hablar("ninos-recreo", 9f);
                yield return new WaitForSeconds(Random.Range(0.6f, 2.6f));
            }
        }

        protected override void Update()
        {
            base.Update();
            float t = Time.time + desfase;
            if (Estado == Modo.Guardado) return;
            if (Time.time > mirar) { mirar = Time.time + 0.25f; bool ver = SePuedeVer(transform.position, 40f); if (ver != cuerpo.enabled) cuerpo.enabled = bulto.enabled = testigo.enabled = ver; }
            if (Estado == Modo.Nadando)
            {
                // patalea en lo bajo, con la cabeza siempre afuera
                if (Vector3.Distance(new Vector3(meta.x, 0, meta.z), new Vector3(transform.position.x, 0, transform.position.z)) < 0.1f)
                    meta = base_ + new Vector3(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f));
                var d = meta - transform.position; d.y = 0;
                caminando = true;
                var giro = d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(-d.normalized) : transform.rotation;
                transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0, transform.eulerAngles.y, 0), Quaternion.Euler(0, giro.eulerAngles.y, 0), 120f * Time.deltaTime) * Quaternion.Euler(-16f, 0, 0);
                var p = Vector3.MoveTowards(transform.position, new Vector3(meta.x, transform.position.y, meta.z), 0.28f * Time.deltaTime);
                p.y = nivel - 0.80f * transform.localScale.y + Mathf.Sin(t * 2.1f) * 0.025f;
                transform.position = p;
            }
            else if (Estado == Modo.Fila)
            {
                var d = meta - transform.position; d.y = 0;
                caminando = d.magnitude > 0.12f;
                if (!caminando) return;
                transform.position += d.normalized * Mathf.Min(d.magnitude, Mathf.Clamp(d.magnitude * 1.6f, 1.2f, 3.4f) * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-d.normalized), 360f * Time.deltaTime);
            }
        }
    }
}
