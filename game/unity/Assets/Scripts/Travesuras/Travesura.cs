using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Donde se puede hacer una de las travesuras del manual: una bolsa, un termo, la olla… Solo aparece si ya encontró la página, y solo se
    /// puede con el cuarto vacío y sin niños cerca. La cámara voltea (Disimulo); si alguien entra a la mitad, se interrumpe.
    /// </summary>
    public class Travesura : Interactuable
    {
        public string id;
        [Tooltip("De qué salón es (0 = de nadie en particular)")]
        public int grupo;
        [Tooltip("Hay que abrirlo primero")]
        public Cajon cajon;

        Jugadas.Jugada J => Jugadas.Por(id);
        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;
        /// Las suyas no: sería ensuciarse sola.
        bool Mia => grupo > 0 && grupo == Cuenta.Grupo && id != Jugadas.Ventilador;
        bool Puesta => id != Jugadas.Lonche && Trampas.Hay(id, grupo);

        /// Para lo que ya se usa de otro modo (el teléfono de dirección): la travesura va colgada, sin estorbar.
        public static Travesura En(Transform padre, string id)
        {
            var t = padre.GetComponentInChildren<Travesura>(true);
            if (t == null)
            {
                var go = new GameObject("travesura");
                go.transform.SetParent(padre, false);
                t = go.AddComponent<Travesura>();
            }
            t.id = id;
            return t;
        }

        /// Lo que hace cualquiera, sin maldad.
        string Normal => id switch { Jugadas.Garrafon => "Servirte agua", Jugadas.Checador => "Checar tu tarjeta", Jugadas.Aire => "Prender el aire", _ => null };
        bool Sabe => (cajon == null || cajon.Abierto) && Trampas.I != null && !Mia && E != null && E.SabeLa(J.pagina) && (id != Jugadas.Llaves || Trampas.LlavesDe == 0);

        public override bool Disponible => Normal != null || Sabe;
        public override string Accion2 => Sabe ? Normal : null;
        public override Gesto Gesto2 => Gesto.Presionar;
        public override void Usar2(Manos manos) => Usarla();
        public override string Accion => !Sabe ? Normal : id == Jugadas.Llaves ? "Tomar unas llaves" : Puesta ? "Ya está lista…" : "Hacer la maldad";
        public override Gesto Gesto => id == Jugadas.Llaves ? Gesto.Tomar : Gesto.Ninguno;

        /// null = se puede.
        string PorQueNo()
        {
            if (Disimulo.I.Activo) return "";
            if (Cuerpo.I.PorQueAquiNo() is { } n) return n + " Espera a otro momento.";
            if (Personaje.HayAlguienCon(transform.position)) return "Hay alguien aquí. Espera a que se vaya.";
            return null;
        }

        void Usarla()
        {
            switch (id)
            {
                case Jugadas.Garrafon:
                    if (Puesta) { Hud.I?.Aviso("Tú sabes de qué está hecha. Mejor no.", 2.5f); return; }
                    AudioSource.PlayClipAtPoint(Sonidos.Tragar(), transform.position, 0.8f);
                    VidaMaestra.I.Comer(Menu.Por("agua"));
                    break;
                case Jugadas.Checador:
                    AudioSource.PlayClipAtPoint(Sonidos.Palanca(), transform.position, 0.6f);
                    if (Puesta) ManosSucias.Ensuciar(EstadoPapel.Popo, 0.15f);
                    Hud.I?.Aviso(Puesta ? "Lo apretaste con todo y sorpresa. Se te olvidó, ¿verdad?" : $"¡Clac! {Cuenta.NombreDe(Cuenta.Grupo)}, {CicloDiaNoche.I.Reloj.Texto}.", 3f);
                    break;
                default:
                    if (!Energia.Hay(Energia.Oficinas)) { Hud.I?.Aviso("No hay corriente en las oficinas."); return; }
                    AudioSource.PlayClipAtPoint(Sonidos.Interruptor(), transform.position, 0.6f);
                    Hud.I?.Aviso(Puesta ? "Sale fresquito… y sale ESO. Lloran los ojos." : "Sale un airecito tibio que huele a guardado.", 3f);
                    if (Puesta && Directora.I != null && Directora.I.EnSuOficina) Directora.I.Sorprenderse(transform.position, "directora-aire");
                    break;
            }
        }

        public override void Usar(Manos manos)
        {
            if (!Sabe) { Usarla(); return; }
            if (Puesta) { Hud.I?.Aviso("Ya está lista. Ahora, paciencia y cara de inocente."); return; }
            if (PorQueNo() is { } no) { if (no != "") Hud.I?.Aviso(no); return; }
            if (id == Jugadas.Ventilador && Apagador.AireDe("salon_" + grupo)) { Hud.I?.Aviso("Está dando vueltas. Primero apaga el ventilador.", 3f); return; }
            if (id is Jugadas.Lonche or Jugadas.Llaves) { DeQuien(); return; }
            Escoger(grupo);
        }

        /// Hay de las cuatro: primero se escoge a quién.
        void DeQuien()
        {
            var filas = new List<PanelLista.Renglon>();
            for (int g = 1; g <= Agenda.Grupos; g++)
            {
                if (g == Cuenta.Grupo) continue;
                int de = g;
                bool ya = Trampas.Hay(id, g);
                filas.Add(new PanelLista.Renglon { titulo = Cuenta.NombreDe(g), detalle = ya ? "Ese ya está" : E.Contra(g) is var k && k > 0 ? $"Ya le hiciste {k}" : "No se lo espera", apagado = ya, boton = id == Jugadas.Llaves ? "Tomar" : "Ese", alTocar = () =>
                {
                    Hud.I.CerrarPaneles();
                    if (id == Jugadas.Llaves) Trampas.TomarLlaves(de); else Escoger(de);
                } });
            }
            Hud.I.AbrirLista(id == Jugadas.Llaves ? "¿Las llaves de quién?" : "¿El lonche de quién?", filas);
        }

        void Escoger(int de)
        {
            var d = VidaMaestra.I.Digestion;
            var filas = new List<PanelLista.Renglon>();
            void Opcion(EstadoPapel que, string titulo)
            {
                if (J.solo != null && J.solo != que) return;
                bool hay = d.Alcanza(que);
                filas.Add(new PanelLista.Renglon { titulo = titulo, detalle = hay ? $"{Jugadas.Puntos(J, que, false)} puntos de cochina" : que == EstadoPapel.Popo ? "No traes. Come algo y espera" : "No traes. Toma algo y espera", apagado = !hay, boton = "Hacerlo", alTocar = () => { Hud.I.CerrarPaneles(); if (VidaMaestra.Puede(que)) StartCoroutine(Hacer(de, que)); } });
            }
            Opcion(EstadoPapel.Pipi, "Pipí");
            Opcion(EstadoPapel.Popo, "Popó");
            // a la bolsa y al cajón también les cabe un papel usado o lo que traiga en la mano
            var trae = Manos.I.Cargando;
            if (trae != null && id is Jugadas.Bolsa or Jugadas.Cajon && trae != null)
            {
                var papel = trae.GetComponent<PedazoPapel>();
                bool sucio = papel != null && papel.Sucio;
                filas.Add(new PanelLista.Renglon { titulo = sucio ? "Echarle el papel sucio" : $"Esconderle {trae.nombre}", detalle = sucio ? $"{Jugadas.Puntos(J, papel.Registro.estado, true)} puntos de cochina" : "Va a preguntarse cómo llegó ahí", boton = "Echarlo", alTocar = () => { Hud.I.CerrarPaneles(); Meter(de, trae, sucio ? papel.Registro.estado : EstadoPapel.Limpio); } });
            }
            Hud.I.AbrirLista($"{J.titulo}{(de > 0 ? $" · {Cuenta.NombreDe(de)}" : "")}", filas);
        }

        void Meter(int de, Agarrable que, EstadoPapel estado)
        {
            Manos.I.Soltar();
            Destroy(que.gameObject);
            if (cajon != null) cajon.Mover(false);
            Trampas.I.Poner(J, de, estado, papel: true);
        }

        public IEnumerator Hacer(int de, EstadoPapel que)
        {
            while (Disimulo.I.Activo) yield return null;
            bool hecho = false;
            Disimulo.I.Hacer(Cuerpo.De(que), () => hecho = true);
            // mientras, puede llegar alguien
            while (!hecho && Disimulo.I.Activo)
            {
                if (Personaje.HayAlguienCon(transform.position) || Ocupacion.HayNinosAqui)
                {
                    Disimulo.I.Cancelar();
                    Hud.I?.Aviso("¡Viene alguien! Te hiciste la que buscaba un lápiz.", 3f);
                    Debug.Log($"[NBP] travesura {id}: interrumpida");
                    yield break;
                }
                yield return null;
            }
            if (!hecho) yield break;
            VidaMaestra.Gastar(que, Gasto.Prenda);
            VidaMaestra.I.Higiene.Ensuciar(que, MemoriaPapel.Ahora);
            ManosSucias.Ensuciar(que, 0.12f);
            if (cajon != null) cajon.Mover(false);
            Trampas.I.Poner(J, de, que, papel: false);
        }
    }
}
