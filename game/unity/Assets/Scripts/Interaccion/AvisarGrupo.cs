using UnityEngine;

namespace Nbp
{
    /// <summary>El pizarrón del salón: desde ahí la maestra le habla a su grupo, para avisarles que sale o para formarlos a la salida.</summary>
    public class AvisarGrupo : Interactuable
    {
        public int grupo;

        static bool HoraDeSalir => CicloDiaNoche.I.Reloj.Hora >= Grupos.SePuedeFormar;
        public override bool Disponible => grupo == Cuenta.Grupo && Grupos.I != null && !Grupos.I.EnFila && Grupos.MiGrupoEnSuSalon && (HoraDeSalir || !Grupos.I.Avisados);
        public override string Accion => HoraDeSalir ? "Formar la fila" : "Avisarles que sales";
        public override Gesto Gesto => Gesto.Ninguno;

        public override void Usar(Manos manos)
        {
            if (HoraDeSalir) Grupos.I.Formar(); else Grupos.I.Avisar();
        }
    }
}
