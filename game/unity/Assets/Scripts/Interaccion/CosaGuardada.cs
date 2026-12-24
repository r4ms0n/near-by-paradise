using UnityEngine;

namespace Nbp
{
    public enum TipoGuardado { MisToallas, ToallasDireccion, Perfume, Remedio, Libreta }

    /// <summary>Lo útil que hay adentro de los casilleros y de los gabinetes de dirección.</summary>
    public class CosaGuardada : Interactuable
    {
        public TipoGuardado tipo;

        static Higiene H => VidaMaestra.I.Higiene;
        static int Hoy => CicloDiaNoche.I.Reloj.Dia;
        public override Gesto Gesto => tipo == TipoGuardado.Perfume ? Gesto.Presionar : Gesto.Tomar;

        public override string Accion => tipo switch
        {
            TipoGuardado.MisToallas => $"Tomar una toalla ({H.casillero})",
            TipoGuardado.ToallasDireccion => "Tomar una toalla",
            TipoGuardado.Perfume => "Ponerte perfume",
            TipoGuardado.Remedio => "Tomar el remedio para la panza",
            _ => "Leer la libreta",
        };

        public override void Usar(Manos manos)
        {
            switch (tipo)
            {
                case TipoGuardado.MisToallas:
                    if (H.casillero <= 0) { Hud.I?.Aviso("Ya no hay. Pide una en dirección."); return; }
                    H.casillero--;
                    Guardar($"en tu casillero quedan {H.casillero}");
                    break;
                case TipoGuardado.ToallasDireccion:
                    if (H.diaGabinete == Hoy) { Hud.I?.Aviso("Ya tomaste la de hoy. Son para todas."); return; }
                    H.diaGabinete = Hoy;
                    Guardar("dale las gracias a la directora");
                    break;
                case TipoGuardado.Perfume:
                    if (H.diaPerfume == Hoy) { Hud.I?.Aviso("Ya te pusiste hoy. Otra vez y te delata."); return; }
                    H.diaPerfume = Hoy;
                    H.perfume = MemoriaPapel.Ahora;
                    AudioSource.PlayClipAtPoint(Sonidos.Rociada(), transform.position, 0.7f);
                    Hud.I?.Aviso("«Brisa de Acapulco». Tapa el olor hora y media; después se revuelve.", 4f);
                    break;
                case TipoGuardado.Remedio:
                    if (H.diaRemedio == Hoy) { Hud.I?.Aviso("Una cucharada al día. Lo dice la etiqueta."); return; }
                    H.diaRemedio = Hoy;
                    VidaMaestra.I.Digestion.Remedio();
                    AudioSource.PlayClipAtPoint(Sonidos.Tragar(), transform.position, 0.8f);
                    Hud.I?.Aviso("Sabe a gis con menta. Baja los gases y el riesgo de diarrea.", 4f);
                    break;
                default:
                    AudioSource.PlayClipAtPoint(Sonidos.Rasgar(), transform.position, 0.4f);
                    Hud.I?.Aviso("«Lunes: revisar el nivel de abajo. Que nadie vuelva a preguntar por qué el elevador pide aceite.»", 6f);
                    Secretos.Encontrar(Secretos.Libreta);
                    break;
            }
            Debug.Log($"[NBP] guardado: {tipo} · bolso {H.bolso} · casillero {H.casillero}");
        }

        static void Guardar(string mas)
        {
            H.bolso++;
            Hud.I?.Aviso($"Una toalla al bolso. Traes {Olor.Cuantas(H.bolso)}; {mas}.", 3.5f);
        }
    }
}
