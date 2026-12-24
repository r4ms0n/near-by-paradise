using System.Collections;
using UnityEngine;

namespace Nbp
{
    /// En la clase de natación: calienta en la orilla, baja por los escalones, hace burbujas, patalea con su tabla, flota de estrellita, nada y sale.
    public partial class Nino
    {
        int puesto = -1;
        bool mojado;
        float rumbo, inclina, hunde, salpica, burbuja;
        Vector3 cad;
        Estilo estilo;
        float ida = 1f;

        public bool Mojado => Estado == Modo.Nadando && mojado;
        public int Carril { get; private set; } = -1;
        /// Su cadera: por ahí lo detiene la maestra al flotar.
        public Vector3 Centro => cad;
        public int Puesto => puesto;
        protected override Estilo Nada => Estado == Modo.Nadando && !caminando ? estilo : Estilo.Ninguno;
        protected override float Hunde => hunde;
        /// Ninguno patalea igual que el de junto.
        protected override float Compas => 0.88f + 0.05f * (numero * 7 % 6);
        /// En la nave gritan: se les oye desde más lejos.
        public override float Alcance => Estado == Modo.Nadando ? 18f : AlcanceVoz;

        static ClaseNatacion Clase => ClaseNatacion.I;

        /// Se integra a la clase en lo que vayan haciendo.
        public void Nadar(string lugar, int cual)
        {
            bool yaVan = PlanNatacion.Mojados(ClaseNatacion.Fase);
            Aparecer(lugar, Modo.Nadando, Clase.Fila(cual), 180f, alAgua: true);
            puesto = cual;
            Carril = ClaseNatacion.CarrilDe(cual);
            mojado = yaVan;
            rumbo = yaVan ? 270f : 0f;
            inclina = 0f;
            ida = 1f;
            if (!yaVan) return;
            cad = Ancla;
            Flotar(0f);
        }

        void Secar()
        {
            mojado = false;
            estilo = Estilo.Ninguno;
            apuro = Apuro.No;
            inclina = hunde = 0f;
            if (Clase != null && puesto >= 0) Clase.Tabla(puesto, false, Vector3.zero, 0f);
            puesto = Carril = -1;
        }

        /// Su lugar en lo bajo cuando no está avanzando.
        Vector3 Ancla => new(Clase.PieDeEscalones - 2.1f - puesto % 2 * 0.75f - (Carril == ClaseNatacion.CarrilMaestra ? 0.75f : 0f), 0f, Clase.ZCarril(Carril) - (Carril == ClaseNatacion.CarrilMaestra ? 0.42f : 0f));

        void EnLaClase()
        {
            if (Clase == null && rutina != null) { StopAllCoroutines(); rutina = null; mojado = caminando = false; estilo = Estilo.Ninguno; }      // se descargó la alberca a media salida
            if (Clase == null || rutina != null) return;
            var f = ClaseNatacion.Fase;
            if (!mojado)
            {
                if (f is FaseClase.Preparar) { estilo = Estilo.Calentar; Mirar(180f); if (Random.value < Time.deltaTime * 0.12f) Hablar("ninos-nado-frio", 7f); return; }
                if (PlanNatacion.Mojados(f) || f == FaseClase.Entrar) { rutina = StartCoroutine(Meterse()); return; }
                estilo = Estilo.Ninguno;                                      // ya salió: se queda formado hasta que se vayan
                Mirar(180f);
                return;
            }
            if (f is FaseClase.Salir or FaseClase.Ninguna or FaseClase.Preparar) { rutina = StartCoroutine(Salirse()); return; }
            float dt = Time.deltaTime, t = Time.time + desfase;
            hunde = 0f;
            if (apuro != Apuro.No) { Apurado(dt); return; }
            switch (f)
            {
                case FaseClase.Tabla:
                    Vuelta(Estilo.Tabla, Clase.PieDeEscalones - 1.5f, Clase.PieDeEscalones - 8.2f, dt);
                    break;
                case FaseClase.Libre:
                    Vuelta(puesto % 2 == 0 ? Estilo.Crol : Estilo.Perrito, Clase.PieDeEscalones - 1.5f, Clase.PieDeEscalones - (puesto % 2 == 0 ? 8.6f : 4.6f), dt);
                    break;
                case FaseClase.Flotar:
                    if (Vector2.Distance(new Vector2(cad.x, cad.z), new Vector2(Ancla.x, Ancla.z)) > 0.35f && estilo != Estilo.Estrella) { Avanzar(Ancla, Estilo.Perrito, dt); break; }
                    estilo = Estilo.Estrella;
                    rumbo = Mathf.MoveTowardsAngle(rumbo, 90f + Mathf.Sin(t * 0.13f) * 9f, 60f * dt);
                    cad += new Vector3(Mathf.Sin(t * 0.21f), 0f, Mathf.Cos(t * 0.17f)) * (0.02f * dt);
                    Flotar(dt);
                    break;
                default:                                                      // Entrar (esperando a los demás) y Burbujas
                    if (Vector2.Distance(new Vector2(cad.x, cad.z), new Vector2(Ancla.x, Ancla.z)) > 0.25f) { Avanzar(Ancla, Estilo.Perrito, dt); break; }
                    estilo = f == FaseClase.Burbujas ? Estilo.Burbujas : Estilo.Parado;
                    rumbo = Mathf.MoveTowardsAngle(rumbo, 270f, 90f * dt);
                    if (f == FaseClase.Burbujas)
                    {
                        float s = Mathf.Sin(t * 1.75f);
                        hunde = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.8f, s));
                        if (hunde > 0.7f && (burbuja += dt) > 0.13f) { burbuja = 0f; Clase.Salpicar(Cabeza.position + Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward * 0.12f, 0.35f); }
                    }
                    Flotar(dt);
                    break;
            }
            if (Random.value < dt * 0.05f) Hablar(f == FaseClase.Flotar ? "ninos-nado-flota" : "ninos-nado", 7f);
        }

        // ------------------------------------------------------------ se cansó

        enum Apuro { No, Cansado, Agarrado }
        Apuro apuro;
        public bool Cansado => apuro == Apuro.Cansado;
        public bool Agarrado => apuro == Apuro.Agarrado;
        public string Quien => Nombre;

        /// Ya no puede más: se queda flotando, con la cara siempre afuera, y pide ayuda.
        public void Cansarse() { apuro = Apuro.Cansado; Clase.Tabla(puesto, false, Vector3.zero, 0f); }
        public void Agarrarse() => apuro = Apuro.Agarrado;
        public void Recuperarse() => apuro = Apuro.No;
        public void Gritar(string situacion) { callados = Time.time + 3f; Decir(situacion); }

        void Apurado(float dt)
        {
            if (apuro == Apuro.Cansado)
            {
                estilo = Estilo.Pide;
                var yo = jugador != null ? jugador.position - cad : Vector3.back;
                rumbo = Mathf.MoveTowardsAngle(rumbo, Mathf.Atan2(yo.x, yo.z) * Mathf.Rad2Deg, 120f * dt);
                Flotar(dt);
                if ((salpica += dt) > 0.4f) { salpica = 0f; Clase.Salpicar(cad + new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f)), 0.6f); }
                return;
            }
            // con el aro va solito a lo bajo; ahí lo suelta y se le pasa
            var pie = new Vector3(Clase.PieDeEscalones - 0.9f, 0f, cad.z);
            Avanzar(pie, Estilo.Agarrado, dt * 1.7f);
        }

        /// Entre sus brazos, al ras del agua: ahí va el aro.
        public Vector3 Abrazo => new(cad.x + Mathf.Sin(rumbo * Mathf.Deg2Rad) * 0.34f, Alberca.I.Nivel + 0.02f, cad.z + Mathf.Cos(rumbo * Mathf.Deg2Rad) * 0.34f);
        public bool EnLoBajo => cad.x > Clase.PieDeEscalones - 1.2f;

        void Mirar(float hacia) => transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Quaternion.Euler(0f, hacia + 180f, 0f), 220f * Time.deltaTime);

        /// De ida y vuelta por su carril.
        void Vuelta(Estilo e, float cerca, float lejos, float dt)
        {
            float z = Clase.ZCarril(Carril) - (Carril == ClaseNatacion.CarrilMaestra ? 0.42f : 0f);
            var m = new Vector3(ida > 0f ? lejos : cerca, 0f, z);
            if (Mathf.Abs(cad.x - m.x) < 0.3f) { ida = -ida; if (Random.value < 0.4f) Hablar("ninos-nado", 7f); }
            Avanzar(m, e, dt);
        }

        void Avanzar(Vector3 m, Estilo e, float dt)
        {
            var d = m - cad; d.y = 0f;
            float quiere = d.sqrMagnitude > 1e-4f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : rumbo, falta = Mathf.Abs(Mathf.DeltaAngle(rumbo, quiere));
            rumbo = Mathf.MoveTowardsAngle(rumbo, quiere, 115f * dt);
            estilo = falta > 40f ? Estilo.Parado : e;                          // para dar la vuelta se endereza
            float va = Brazada.Rapidez(estilo) * Compas * Mathf.Clamp01(1f - falta / 60f) * Mathf.Lerp(0.5f, 1f, Mathf.Abs(inclina) / 45f);
            // avanza a jalones, con cada patada
            va *= 0.86f + 0.14f * Mathf.Sin(patada * Mathf.PI * 2f);
            cad += Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward * (Mathf.Min(va * dt, d.magnitude));
            Flotar(dt);
            if (inclina > 30f && (salpica += dt) > (estilo == Estilo.Perrito ? 0.32f : 0.15f) / Compas)
            {
                salpica = 0f;
                Clase.Salpicar(cad - Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward * (0.52f * transform.localScale.y) + Vector3.right * Random.Range(-0.06f, 0.06f), estilo == Estilo.Perrito ? 0.4f : 1f);
            }
        }

        /// Acomoda el cuerpo en el agua: parado, con la barbilla de fuera; acostado, la cadera casi al ras.
        void Flotar(float dt)
        {
            float quiere = Brazada.Inclina(estilo), esc = transform.localScale.y;
            inclina = Mathf.MoveTowards(inclina, quiere, 70f * dt);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Abs(inclina) / 74f), t = Time.time + desfase;
            float parado = Alberca.I.Nivel - 0.83f * esc + AltoDeCadera - hunde * 0.15f, acostado = Alberca.I.Nivel - (inclina < 0f ? 0.055f : 0.085f) * esc;
            cad.y = Mathf.Lerp(parado, acostado, k) + Mathf.Sin(t * 2.1f) * Mathf.Lerp(0.020f, 0.008f, k);
            PonerEnAgua(cad, rumbo, inclina);
        }

        protected override void DespuesDePosar()
        {
            if (Estado != Modo.Nadando || Clase == null) return;
            bool con = mojado && estilo == Estilo.Tabla && inclina > 50f;
            Clase.Tabla(puesto, con, con ? (ManoIzq.position + ManoDer.position) * 0.5f : Vector3.zero, rumbo);
        }

        /// De la fila a los escalones, uno tras otro, y de ahí a su lugar.
        IEnumerator Meterse()
        {
            estilo = Estilo.Ninguno;
            yield return new WaitForSeconds((ClaseNatacion.Nadadores - 1 - puesto) * 0.5f);
            float z = Clase.ZCarril(Carril);
            yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, Clase.Fila(0).z), new Vector3(Clase.Andador, 0f, z) }, 1.7f);
            if (puesto % 3 == 0) Hablar("ninos-nado-frio", 5f);
            yield return Bajar(-1f, Clase.PieDeEscalones - 0.35f);
            cad = transform.position + Vector3.up * AltoDeCadera;
            rumbo = 270f;
            inclina = 0f;
            mojado = true;
            Clase.Salpicar(cad, 1f);
            rutina = null;
        }

        /// Por los escalones, de lado = -1 hacia el agua o 1 hacia la orilla.
        IEnumerator Bajar(float lado, float hasta)
        {
            caminando = true;
            while ((hasta - transform.position.x) * lado > 0.03f && Clase != null)
            {
                var p = transform.position;
                p.x += lado * 0.95f * Time.deltaTime;
                p.y = Mathf.Max(Clase.Piso(p.x), Alberca.I.Nivel - 0.83f * transform.localScale.y);
                transform.position = p;
                transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Quaternion.LookRotation(Vector3.left * lado), 300f * Time.deltaTime);      // el modelo ve hacia su -z
                yield return null;
            }
            caminando = false;
        }

        IEnumerator Subirse(float espera)
        {
            for (float t = 0f; t < espera; t += Time.deltaTime) { estilo = Estilo.Parado; Flotar(Time.deltaTime); yield return null; }
            var pie = new Vector3(Clase.PieDeEscalones - 0.3f, 0f, cad.z);
            while (mojado && cad.x < pie.x - 0.25f) { Avanzar(pie, Estilo.Perrito, Time.deltaTime * 1.6f); yield return null; }
            mojado = false;
            estilo = Estilo.Ninguno;
            Clase.Tabla(puesto, false, Vector3.zero, 0f);
            transform.SetPositionAndRotation(new Vector3(cad.x, cad.y - AltoDeCadera, cad.z), Quaternion.Euler(0f, 90f + 180f, 0f));
            yield return Bajar(1f, Clase.Andador);
            transform.position = new Vector3(transform.position.x, 0.03f, transform.position.z);
        }

        /// Se acabó la clase: sale y se forma otra vez.
        IEnumerator Salirse()
        {
            yield return Subirse(puesto * 0.5f);
            yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, Clase.Fila(0).z), Clase.Fila(puesto) }, 1.3f);
            rutina = null;
        }

        /// Sonó la alarma: sale por los escalones, voltea a ver cómo se va el agua y se sienta en las gradas con los demás.
        public void ALasGradas(Asiento silla, float espera)
        {
            StopAllCoroutines();
            caminando = false;
            rutina = StartCoroutine(Refugiarse(silla, espera));
        }

        IEnumerator Refugiarse(Asiento silla, float espera)
        {
            string lugar = Lugar;
            if (mojado) yield return Subirse(espera); else { estilo = Estilo.Ninguno; yield return new WaitForSeconds(espera); }
            yield return Encarar(transform.position + Vector3.left * 3f);
            Hablar("ninos-nado-alarma", 4f);
            yield return new WaitForSeconds(3.5f + puesto * 0.35f);
            const float pasillo = 37.05f;                                     // entre el agua y las gradas
            if (silla == null) { rutina = null; yield break; }
            yield return Caminar(new[] { new Vector3(Clase.Andador, 0f, transform.position.z), new Vector3(Clase.Andador, 0f, pasillo), new Vector3(silla.transform.position.x, 0f, pasillo), new Vector3(silla.transform.position.x, 0f, silla.transform.position.z - 0.42f) }, 1.4f);
            Sentar(lugar, silla, alAgua: true);
        }
    }
}
