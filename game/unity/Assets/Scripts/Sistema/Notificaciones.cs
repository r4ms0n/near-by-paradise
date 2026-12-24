using System;
using System.Collections.Generic;

namespace Nbp
{
    /// <summary>
    /// Lo que guarda la campanita. Un pendiente está mientras haga falta y se va solo al cumplirse; una novedad (un pago, una medalla) se va
    /// después de leerla. Sin escena, para probarlo.
    /// </summary>
    public class Notificaciones
    {
        public class Nota
        {
            public string id, titulo, detalle, icono;
            /// Qué se dice cuando se cumple; null = se quita calladita.
            public string alCumplir;
            public bool urgente, novedad, leida;
        }

        public const int Tope = 12;
        readonly List<Nota> notas = new();
        int cuenta;

        /// Primero lo urgente, luego lo pendiente y al final las novedades, de la más nueva a la más vieja.
        public IReadOnlyList<Nota> Todas => notas;
        public int SinLeer { get { int n = 0; foreach (var x in notas) if (!x.leida) n++; return n; } }
        public bool Urge => notas.Exists(n => n.urgente);
        /// Cambia cada vez que hay que volver a dibujar la lista.
        public int Version { get; private set; }

        /// Llegó una nota nueva.
        public event Action<Nota> Llego;
        /// Se cumplió un pendiente.
        public event Action<Nota> Cumplida;

        /// Se llama seguido con cómo están las cosas: pone, actualiza o quita el pendiente.
        public void Pendiente(string id, bool hay, string titulo, string detalle, string icono, bool urgente = false, string alCumplir = null)
        {
            var n = notas.Find(x => x.id == id);
            if (!hay)
            {
                if (n == null) return;
                notas.Remove(n);
                Version++;
                Cumplida?.Invoke(n);
                return;
            }
            if (n != null && n.titulo == titulo && n.detalle == detalle && n.urgente == urgente) return;
            bool nueva = n == null, seAgrava = n != null && urgente && !n.urgente;
            if (nueva) n = new Nota { id = id };
            else notas.Remove(n);
            n.titulo = titulo; n.detalle = detalle; n.icono = icono; n.urgente = urgente; n.alCumplir = alCumplir;
            if (seAgrava) n.leida = false;
            Meter(n);
            if (nueva || seAgrava) Llego?.Invoke(n);
        }

        public void Novedad(string titulo, string icono, string detalle = null)
        {
            var n = new Nota { id = "novedad" + cuenta++, titulo = titulo, detalle = detalle, icono = icono, novedad = true };
            Meter(n);
            while (notas.Count > Tope && notas[^1].novedad) notas.RemoveAt(notas.Count - 1);
            Llego?.Invoke(n);
        }

        static int Orden(Nota n) => n.urgente ? 0 : n.novedad ? 2 : 1;

        void Meter(Nota n)
        {
            int i = 0;
            while (i < notas.Count && Orden(notas[i]) < Orden(n)) i++;
            notas.Insert(i, n);
            Version++;
        }

        /// Abrió la lista: ya vio todo.
        public void Leer() { foreach (var n in notas) n.leida = true; Version++; }

        /// La cerró: las novedades ya leídas no hacen falta; los pendientes se quedan hasta cumplirse.
        public void Cerrar() { if (notas.RemoveAll(n => n.novedad && n.leida) > 0) Version++; }

        public static string IconoDe(string texto) =>
            texto.Contains("+$") ? "moneda" : texto.Contains("edalla") ? "medalla" : texto.Contains("ecreto") ? "secreto" : texto.Contains("queja") || texto.Contains("descont") || texto.Contains("no te pagaron") ? "alerta" : texto.Contains("$") ? "moneda" : "sobre";
    }
}
