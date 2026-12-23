using UnityEngine;

namespace Nbp
{
    /// <summary>Una hoja arrancada del Manual de la Cochina Mayor: enseña varias travesuras. Sin el manual, es un papel viejo que no se entiende.</summary>
    public class PaginaManual : Interactuable
    {
        public int numero = 1;

        static readonly string[] Temas = { "Cosas ajenas", "En la cocina", "De sorpresa", "Obras maestras" };
        static Expediente E => VidaMaestra.I != null ? VidaMaestra.I.Expediente : null;

        public override bool Disponible => E != null && !E.paginas.Contains(numero);
        public override string Accion => "Recoger la hoja";
        public override Gesto Gesto => Gesto.Tomar;

        void Update() { if (E != null && E.paginas.Contains(numero)) gameObject.SetActive(false); }

        public override void Usar(Manos manos)
        {
            if (!Manual.Sabe) { Hud.I?.Aviso("Una hoja vieja arrancada de un libro. Sin el resto no se entiende nada.", 3.5f); return; }
            E.paginas.Add(numero);
            VidaMaestra.I.Guardar();
            AudioSource.PlayClipAtPoint(Sonidos.Rasgar(), transform.position, 0.5f);
            var lista = new System.Text.StringBuilder();
            foreach (var j in Jugadas.Todas) if (j.pagina == numero && j.id != Jugadas.Venganza) lista.Append(lista.Length > 0 ? " · " : "").Append(j.titulo);
            Hud.I.Descubrir("manual", $"Página arrancada: {Temas[numero - 1]}", "La letra es la misma del manual. Trae dibujos, manchas y una advertencia: «Nunca con niños. Ellos no tienen la culpa».", lista.ToString());
            Debug.Log($"[NBP] manual: página {numero} · tiene {E.paginas.Count} de 4");
            gameObject.SetActive(false);
        }
    }
}
