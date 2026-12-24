using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Lo que se les ve hacer cuando caen en una travesura: caminan hasta la cosa, alargan la mano, beben, se sientan, se agachan. La mano se
    /// acomoda encima de la pose del cuadro, así que también sirve para quien no puede dejar su lugar (Juana, la directora).
    /// </summary>
    public abstract partial class Personaje
    {
        Vector3? manoA;
        bool aLaBoca, alCuello, alOido;
        float manoVista;
        GameObject enLaMano;

        /// Tiene su propia rutina y no la puede dejar: solo mueve la mano.
        public bool PuedeActuar => SePuedeVoltear;
        public bool Actuando { get; private set; }
        /// ¿La está viendo quien juega?
        public bool LaVen => PuedeNotar && jugador != null && Vector3.Distance(jugador.position, transform.position) < 15f && SePuedeVer(transform.position, 15f);

        Vector3 Boca => cabeza.position + transform.up * 0.045f - transform.forward * 0.13f;

        void AcomodarMano()
        {
            bool va = manoA != null || aLaBoca || alCuello || alOido;
            manoVista = Mathf.MoveTowards(manoVista, va ? 1f : 0f, Time.deltaTime * 2.8f);
            if (va)
                ultimaMano = aLaBoca ? Boca - transform.forward * 0.05f - transform.up * 0.05f : alCuello ? cabeza.position - transform.up * 0.07f - transform.forward * 0.10f + transform.right * (0.03f * Mathf.Sin(Time.time * 9f))
                    : alOido ? cabeza.position + transform.up * 0.05f + transform.right * (Mathf.Sign(transform.InverseTransformPoint(brazoDer.position).x) * 0.10f) - transform.forward * 0.04f : manoA.Value;
            if (manoVista > 0.001f) Alcanzar(true, ultimaMano, Mathf.SmoothStep(0f, 1f, manoVista));
            if (enLaMano != null) enLaMano.transform.position = manoDer.position - transform.forward * 0.05f + transform.up * 0.02f;
        }

        Vector3 ultimaMano;

        void Traer(PrimitiveType forma, Vector3 tam, Color color)
        {
            Guardar();
            enLaMano = GameObject.CreatePrimitive(forma);
            enLaMano.name = "en_la_mano";
            Destroy(enLaMano.GetComponent<Collider>());
            enLaMano.transform.localScale = tam;
            var r = enLaMano.GetComponent<Renderer>();
            r.sharedMaterial = Cuerpo.I.materiales.trozo;
            var b = new MaterialPropertyBlock();
            b.SetColor("_BaseColor", color);
            r.SetPropertyBlock(b);
        }

        void Guardar() { if (enLaMano != null) Destroy(enLaMano); enLaMano = null; }

        void SoltarMano() { manoA = null; aLaBoca = alCuello = alOido = false; Guardar(); }

        /// Hace lo que toca y, en el momento justo, avisa. Devuelve si pudo.
        public bool Representar(string id, Vector3 punto, System.Action alMomento)
        {
            if (Actuando) return false;
            bool camina = PuedeActuar;                                    // se pregunta antes de marcarla ocupada
            Actuando = true;
            if (camina)
            {
                if (rutina != null) StopCoroutine(rutina);
                rutina = StartCoroutine(Acto(id, punto, alMomento, true));
            }
            else StartCoroutine(Acto(id, punto, alMomento, false));
            return true;
        }

        IEnumerator Acto(string id, Vector3 punto, System.Action alMomento, bool camina)
        {
            caminando = false;
            if (camina && id == Jugadas.Checador)                        // viene desde su salón, por el pasillo
            {
                yield return IrPorElPatio(new Vector3(6.325f, 0f, -4.95f), 1.9f);
                yield return Caminar(new[] { new Vector3(6.325f, 0f, -6.9f) }, 1.4f, cerrarAlFinal: true);
            }
            if (camina && id != Jugadas.Llaves) yield return Acercarse(punto);
            switch (id)
            {
                case Jugadas.Silla:
                    if (camina) yield return SentarseEn(punto, 2.2f, alMomento); else alMomento();
                    break;
                case Jugadas.Zapatos:                                    // se agacha a ponérselos
                    agachada = 0.9f;
                    yield return new WaitForSeconds(1.8f);
                    agachada = 0f;
                    yield return new WaitForSeconds(0.5f);
                    alMomento();
                    break;
                case Jugadas.Termo: case Jugadas.Garrafon: case Jugadas.Salsa: case Jugadas.Lonche: case Jugadas.Pastel: case Jugadas.Olla:
                {
                    PuertaMueble refri = null;
                    if (id == Jugadas.Lonche) foreach (var p in FindObjectsByType<PuertaMueble>()) if (p.name == "refri_maestras") refri = p;
                    bool estaba = refri != null && refri.Abierta;
                    if (refri != null && camina) { refri.Abrir(); yield return new WaitForSeconds(0.8f); }
                    if (camina || Vector3.Distance(punto, transform.position) < 1.8f) manoA = punto;
                    yield return new WaitForSeconds(0.8f);
                    if (id is Jugadas.Termo or Jugadas.Garrafon) Traer(PrimitiveType.Cylinder, new Vector3(0.07f, 0.05f, 0.07f), id == Jugadas.Termo ? new Color(0.70f, 0.18f, 0.16f) : new Color(0.93f, 0.93f, 0.90f));
                    else if (id == Jugadas.Olla) Traer(PrimitiveType.Cylinder, new Vector3(0.05f, 0.012f, 0.05f), new Color(0.55f, 0.38f, 0.22f));
                    else if (id == Jugadas.Salsa) Traer(PrimitiveType.Cylinder, new Vector3(0.12f, 0.006f, 0.12f), new Color(0.88f, 0.74f, 0.46f));
                    else Traer(PrimitiveType.Cube, new Vector3(0.07f, 0.05f, 0.06f), id == Jugadas.Pastel ? new Color(0.86f, 0.52f, 0.58f) : new Color(0.80f, 0.62f, 0.38f));
                    manoA = null;
                    aLaBoca = true;
                    yield return new WaitForSeconds(0.7f);
                    if (SeOye) AudioSource.PlayClipAtPoint(id is Jugadas.Termo or Jugadas.Garrafon ? Sonidos.Tragar() : Sonidos.Masticar(), Boca, 0.8f);
                    yield return new WaitForSeconds(1.2f);
                    SoltarMano();
                    if (refri != null && camina && !estaba) refri.Cerrar();
                    yield return new WaitForSeconds(0.4f);
                    alMomento();
                    break;
                }
                case Jugadas.Perfume:
                    manoA = punto;
                    yield return new WaitForSeconds(0.8f);
                    Traer(PrimitiveType.Cube, new Vector3(0.05f, 0.08f, 0.04f), new Color(0.48f, 0.34f, 0.60f));
                    manoA = null;
                    alCuello = true;
                    yield return new WaitForSeconds(0.6f);
                    for (int k = 0; k < 2; k++) { if (SeOye) AudioSource.PlayClipAtPoint(Sonidos.Rociada(), Boca, 0.7f); yield return new WaitForSeconds(0.6f); }
                    SoltarMano();
                    alMomento();
                    break;
                case Jugadas.Telefono:
                    manoA = punto;
                    yield return new WaitForSeconds(0.7f);
                    Traer(PrimitiveType.Cube, new Vector3(0.04f, 0.17f, 0.04f), new Color(0.10f, 0.10f, 0.11f));
                    manoA = null;
                    alOido = true;
                    yield return new WaitForSeconds(1.0f);
                    alMomento();
                    yield return new WaitForSeconds(0.6f);
                    SoltarMano();
                    break;
                case Jugadas.Cajon:
                {
                    Cajon cajon = null;
                    foreach (var c in FindObjectsByType<Cajon>()) if (Vector3.Distance(c.transform.position, punto) < 1f) cajon = c;
                    if (cajon != null) cajon.Mover(true);
                    manoA = punto;
                    yield return new WaitForSeconds(1.5f);
                    alMomento();
                    SoltarMano();
                    yield return new WaitForSeconds(0.8f);
                    if (cajon != null) cajon.Mover(false);
                    break;
                }
                case Jugadas.Ventilador:                                 // el punto es el del apagador
                    manoA = punto;
                    yield return new WaitForSeconds(0.8f);
                    AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), punto, 0.6f);
                    SoltarMano();
                    yield return new WaitForSeconds(0.9f);
                    alMomento();
                    break;
                case Jugadas.Llaves:
                    yield return PorSusLlaves(punto, alMomento);
                    break;
                default:                                                 // bolsa, suéter, checador
                    manoA = punto;
                    yield return new WaitForSeconds(id == Jugadas.Bolsa ? 1.7f : 1.0f);
                    if (id == Jugadas.Checador && SeOye) AudioSource.PlayClipAtPoint(Sonidos.Palanca(), punto, 0.6f);
                    alMomento();
                    SoltarMano();
                    break;
            }
            yield return new WaitForSeconds(3.2f);                       // con la cara puesta mientras lo dice
            Actuando = false;
            if (camina) rutina = null;
        }

        /// Por donde quepa, hasta tenerlo al alcance de la mano.
        IEnumerator Acercarse(Vector3 punto)
        {
            List<Vector3> camino = null;
            var sala = GestorZonas.I.SalaEn(punto);                       // sin salirse: del otro lado del muro puede quedar «más cerca»
            yield return Rutas.BuscarPorPartes(transform.position, new Vector3(punto.x, transform.position.y, punto.z), p => GestorZonas.I.SalaEn(p) == sala && Rutas.HayLugar(p), c => camino = c);
            if (camino != null && camino.Count > 0) yield return Caminar(camino, 1.4f);
            yield return Encarar(punto);
        }

        GameObject sueter, colgado;

        /// El cárdigan viene cosido a su medida (personas.py): guardado hasta que se lo pone.
        void GuardarSueter()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.EndsWith("sueter")) { sueter = r.gameObject; sueter.SetActive(false); }
        }

        /// Se lo pone, y el de su silla desaparece mientras lo trae.
        public void PonerseSueter(string cual)
        {
            if (sueter == null) return;
            sueter.SetActive(true);
            colgado = GameObject.Find(cual);
            if (colgado != null) colgado.SetActive(false);
        }

        public void QuitarseSueter()
        {
            if (sueter != null) sueter.SetActive(false);
            if (colgado != null) colgado.SetActive(true);
            colgado = null;
        }

        bool sentadaAqui;

        IEnumerator SentarseEn(Vector3 asiento, float segundos, System.Action alMomento)
        {
            var parada = transform.position;
            Asiento silla = null;
            foreach (var a in FindObjectsByType<Asiento>()) if (Vector3.Distance(a.transform.position, asiento) < 0.5f) silla = a;
            var donde = silla != null ? silla.transform.position : asiento;
            var mira = silla != null ? Quaternion.Euler(0, silla.giro + 180f, 0) : transform.rotation;      // el modelo mira hacia su -z
            sentadaAqui = true;
            var giro = transform.rotation;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(parada, new Vector3(donde.x, parada.y, donde.z), Mathf.SmoothStep(0, 1, t)), Quaternion.Slerp(giro, mira, t));
                yield return null;
            }
            yield return new WaitForSeconds(segundos * 0.5f);
            alMomento();
            yield return new WaitForSeconds(segundos);
            sentadaAqui = false;
            var alla = transform.position;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.7f) { transform.position = Vector3.Lerp(alla, parada, Mathf.SmoothStep(0, 1, t)); yield return null; }
            transform.position = parada;
        }

        /// Se da cuenta de que no las trae, va al baño y las ve al fondo de la taza.
        IEnumerator PorSusLlaves(Vector3 taza, System.Action alMomento)
        {
            Decir("companera-sinllaves");
            yield return MirarAlrededor(1.8f);
            // primero hasta el baño; cuál taza se sabe ya que está cargado
            var b = Intendenta.I.banos[System.Array.FindIndex(Intendenta.I.banos, x => x.nombre == "maestras")];
            yield return IrPorElPatio(b.afuera.position, 2.0f);
            yield return Caminar(new[] { b.dentro.position }, 1.6f);
            taza = Trampas.TazaConLlaves(this) ?? taza;
            yield return Acercarse(taza);
            alMomento();
            yield return new WaitForSeconds(3.4f);
            if (Random.value < 0.5f) yield break;                        // se las deja al drenaje
            agachada = 0.75f;
            manoA = taza + Vector3.up * 0.05f;
            yield return new WaitForSeconds(0.9f);
            if (SeOye) AudioSource.PlayClipAtPoint(Sonidos.Chapuzon(), taza, 0.8f);
            yield return new WaitForSeconds(0.9f);
            agachada = 0f;
            SoltarMano();
            asco = 1f;
            Decir("companera-rescatallaves");
        }
    }
}
