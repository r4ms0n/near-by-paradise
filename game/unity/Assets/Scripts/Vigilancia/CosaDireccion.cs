using UnityEngine;

namespace Nbp
{
    public enum Cosa { Grabadora, Telefono, Expedientes, Impresora, CajaFuerte, Microfono, Llavero }

    /// <summary>Lo que se puede usar en la oficina de la directora. Varias cosas solo se pueden hacer cuando ella no está.</summary>
    public class CosaDireccion : Interactuable
    {
        public Cosa cosa;

        static bool SeQueda => Directora.I != null && Directora.I.EnSuOficina;
        static Expediente Expediente => VidaMaestra.I.Expediente;
        static int Hoy => CicloDiaNoche.I.Reloj.Dia;
        int llamadas;

        public override Gesto Gesto => cosa is Cosa.Llavero or Cosa.Telefono or Cosa.Expedientes ? Gesto.Tomar : cosa == Cosa.CajaFuerte ? Gesto.Girar : Gesto.Presionar;
        public override Gesto Gesto2 => cosa == Cosa.Expedientes ? Gesto.Cortar : Gesto.Presionar;

        public override string Accion => cosa switch
        {
            Cosa.Grabadora => "Ver las grabaciones",
            Cosa.Telefono => "Hacer una llamada",
            Cosa.Expedientes => "Ver tu expediente",
            Cosa.Impresora => "Sacar una hoja",
            Cosa.CajaFuerte => "Girar la perilla",
            Cosa.Microfono => "Hablar por el altavoz",
            _ => PuertaCaseta.TraeLlave ? "Devolver la llave" : "Tomar la llave de máquinas",
        };

        public override string Accion2 => cosa switch
        {
            Cosa.Microfono => "Un pedo por el altavoz",
            Cosa.Telefono when Expediente.SabeLa(3) && !Trampas.Hay(Jugadas.Telefono) => "Embarrar la bocina",
            Cosa.Expedientes when !SeQueda && Expediente.quejasMes > 0 => "Arrancar una queja",
            Cosa.Llavero => LlaveEmergencia.Trae ? "Devolver la de emergencia" : "Pedir la de emergencia",
            _ => null,
        };

        bool SinCorriente()
        {
            if (Energia.Hay(Energia.Oficinas)) return false;
            Hud.I?.Aviso("No hay corriente en las oficinas.");
            return true;
        }

        public override void Usar(Manos manos)
        {
            switch (cosa)
            {
                case Cosa.Grabadora:
                    if (SinCorriente()) return;
                    if (SeQueda && !Rangos.Abre(Expediente.Rango, Permiso.Camaras)) { Directora.I.Regañar("directora-camaras"); return; }
                    AbrirCinta();
                    break;
                case Cosa.Telefono:
                    string[] quien = { "«Tortillería La Esperanza, ¿cuántos kilos?»", "«Papelería Lulú… ya cerramos.»", "Suena ocupado.", "«¿Bueno? ¿Bueno? ¡Ya dejen de marcar!»", "«Pollería El Güero: hoy hay rosticeado.»" };
                    Sonar(Sonidos.Tecla(), 0.5f);
                    Hud.I?.Aviso(quien[llamadas++ % quien.Length], 3.5f);
                    break;
                case Cosa.Expedientes: Hud.I.AbrirExpediente(); break;
                case Cosa.Impresora:
                    if (SinCorriente()) return;
                    Sonar(Sonidos.Charola(), 0.6f);
                    var hoja = PedazoPapel.Crear(new RegistroPapel { origen = "administracion", zona = "administracion", largo = 0.35f, semilla = Random.Range(1, 1 << 20), cuando = MemoriaPapel.Ahora }, Cuerpo.I.materiales, manos.PuntoCarga);
                    manos.Tomar(hoja.Agarrable);
                    Hud.I?.Aviso("Una hoja recién salida.", 2f);
                    break;
                case Cosa.CajaFuerte:
                    Sonar(Sonidos.Palanca(), 0.5f);
                    Hud.I?.Aviso("Clic… clic… clic. No abre: falta la combinación.");
                    break;
                case Cosa.Microfono:
                    if (SinCorriente()) return;
                    Vocear(Sonidos.Timbre(), 0.5f);
                    Hud.I?.Aviso("«Atención, maestras: a la que dejó su lonche en el casillero… ya camina solo.»", 4.5f);
                    break;
                default: Llavero(); break;
            }
            Debug.Log($"[NBP] dirección: {cosa} · directora presente {SeQueda}");
        }

        public override void Usar2(Manos manos)
        {
            if (cosa == Cosa.Microfono)
            {
                if (SinCorriente()) return;
                Vocear(Sonidos.Pedo(Random.Range(0, Sonidos.Pedos)), 1f);
                Hud.I?.Aviso(Ocupacion.HayNinos(Ocupacion.Ahora("patio")) ? "¡PRRRT! Todo el patio se está riendo." : "¡PRRRT! Se oyó en todo el kinder.", 3f);
                if (SeQueda) Directora.I.Regañar("directora-pedo");
                GestorTravesuras.I.Reportar(new EventoTravesura { nombre = "un pedo por el altavoz", posicion = transform.position, ruido = 1f, visibilidad = 0.6f });
                Debug.Log("[NBP] dirección: pedo por el altavoz");
            }
            else if (cosa == Cosa.Telefono && Accion2 != null) Travesura.En(transform, Jugadas.Telefono).Usar(manos);
            else if (cosa == Cosa.Llavero) PedirEmergencia();
            else if (cosa == Cosa.Expedientes && Accion2 != null)
            {
                Sonar(Sonidos.Rasgar(), 0.7f);
                Expediente.ArrancarQueja();
                Hud.I?.Aviso($"Una queja menos. Quedan {Expediente.quejasMes} este mes.");
                Debug.Log($"[NBP] dirección: arrancó una queja · quedan {Expediente.quejasMes}");
            }
        }

        void Llavero()
        {
            if (PuertaCaseta.TraeLlave) { PuertaCaseta.LlaveDelDia = 0; Hud.I?.Aviso("La llave, de vuelta en su gancho."); return; }
            if (SeQueda && !Rangos.Abre(Expediente.Rango, Permiso.Llaves)) { Directora.I.Regañar("directora-llaves"); return; }
            PuertaCaseta.LlaveDelDia = Hoy;
            Sonar(Sonidos.Tecla(), 0.4f);
            Hud.I?.Aviso("Tienes la llave del cuarto de máquinas. Mañana la van a echar de menos.");
        }

        /// La de la caja roja de la alberca no se toma: se pide, y solo mientras su grupo nada.
        void PedirEmergencia()
        {
            if (LlaveEmergencia.Trae) { LlaveEmergencia.Devolver(); Hud.I?.Aviso("Le regresaste la llave de emergencia."); return; }
            if (!SeQueda) { Hud.I?.Aviso("Ese gancho está vacío: la llave de emergencia la trae la directora.", 4f); return; }
            bool toca = LlaveEmergencia.TocaAhora;
            Directora.I.Regañar(toca ? "directora-emergencia-da" : "directora-emergencia-no");
            if (toca)
            {
                LlaveEmergencia.Tomar();
                Sonar(Sonidos.Tecla(), 0.4f);
                Hud.I?.Aviso("Tienes la llave de emergencia hasta que acabe natación.", 4f);
            }
            Debug.Log($"[NBP] emergencia: pidió la llave · le toca {toca}");
        }

        void Sonar(AudioClip clip, float volumen) => AudioSource.PlayClipAtPoint(clip, transform.position, volumen);

        /// Sale por las bocinas del pasillo y un poco aquí mismo.
        void Vocear(AudioClip clip, float volumen)
        {
            foreach (var b in Altavoz.Bocinas) b.PlayOneShot(clip, volumen);
            Sonar(clip, volumen * 0.35f);
        }

        // ------------------------------------------------------------ la cinta

        public static void AbrirCinta()
        {
            var cinta = SistemaCamaras.I.Cinta;
            var filas = new System.Collections.Generic.List<PanelLista.Renglon>();
            bool sola = !SeQueda;
            for (int i = cinta.cinta.Count - 1; i >= 0 && filas.Count < 6; i--)
            {
                var g = cinta.cinta[i];
                filas.Add(new PanelLista.Renglon
                {
                    titulo = $"{g.Cuando} · {g.camara}", detalle = $"Se ve: {g.que}, en {g.lugar}{(g.revisada ? " · ya la vio la directora" : "")}", boton = "Borrar", apagado = !sola,
                    alTocar = () => { if (Borrar(() => cinta.Borrar(g))) AbrirCinta(); },
                });
            }
            if (filas.Count == 0) filas.Add(new PanelLista.Renglon { titulo = "No hay nada grabado", detalle = "Las cámaras solo guardan lo que se sale de lo normal." });
            Hud.I.AbrirLista(sola ? "Grabaciones · la oficina está sola" : "Grabaciones · la directora está viendo", filas);
        }

        static bool Borrar(System.Action hacer)
        {
            if (SeQueda) { Hud.I?.Aviso("Con la directora aquí, ni se te ocurra."); return false; }
            hacer();
            Debug.Log($"[NBP] cámaras: borró una grabación · quedan {SistemaCamaras.I.Cinta.cinta.Count}");
            return true;
        }
    }
}
