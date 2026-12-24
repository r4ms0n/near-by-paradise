using UnityEngine;

namespace Nbp
{
    /// <summary>Hablar con la directora en su oficina para que la deje salir del salón en horas de clase.</summary>
    public class PedirPermiso : Interactuable
    {
        public override bool Disponible => Directora.I != null && Directora.I.EnSuOficina && !Directora.I.Ocupada && !Quejas.Hay;
        public override string Accion => "Pedir permiso";
        public override Gesto Gesto => Gesto.Ninguno;
        public override string Accion2 => Ajenas.I != null && Ajenas.I.HayQueAcusar ? "Acusar a alguien" : null;
        public override Gesto Gesto2 => Gesto.Ninguno;
        public override void Usar2(Manos manos) { if (Accion2 != null) Ajenas.I.Acusar(); }

        public override void Usar(Manos manos)
        {
            var e = VidaMaestra.I.Expediente;
            float ahora = MemoriaPapel.Ahora;
            if (e.ConPermiso(ahora)) { Hud.I?.Aviso($"Ya tienes permiso hasta las {Hud.Hora(e.permisoHasta)}."); return; }
            var r = CicloDiaNoche.I.Reloj;
            if (r.Periodo is not (Periodo.Clases or Periodo.Natacion or Periodo.Entrada)) { Hud.I?.Aviso("A esta hora no hace falta permiso."); return; }
            var razon = Permisos.Para(VidaMaestra.I.Higiene, e, ahora);
            Debug.Log($"[NBP] permiso: {razon}");
            if (razon == Razon.Ninguna) { Directora.I.Regañar("directora-permiso-no"); return; }
            Directora.I.DarPermiso(razon, razon == Razon.Toalla ? "directora-toalla" : razon == Razon.Limpiarse ? "directora-olor" : "directora-permiso");
        }
    }
}
