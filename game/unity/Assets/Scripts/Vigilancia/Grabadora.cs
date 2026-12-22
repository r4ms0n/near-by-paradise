using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    [Serializable]
    public class Grabacion
    {
        public int dia;
        public float hora;
        public string camara, que, lugar, zona;
        public Vector3 punto;
        /// Es de las que ameritan queja.
        public bool grave;
        public bool revisada;
        public string Cuando => $"{RelojJuego.Dias[(dia - 1) % 7]} {(int)hora:00}:{(int)((hora - (int)hora) * 60f):00}";
    }

    /// <summary>Lo que alcanzaron a grabar las cámaras (sin escena, para probarlo). La directora lo revisa cada mañana; antes se puede borrar.</summary>
    [Serializable]
    public class Grabadora
    {
        public const int Maximo = 12;
        /// A esta hora la directora ve lo del día anterior.
        public const float HoraDeRevision = 8.75f;
        /// Qué tan cerca tiene que estar lo encontrado para que la grabación sirva de prueba.
        const float Cerca = 1.6f;

        public List<Grabacion> cinta = new();

        /// La misma escena vista por dos cámaras, o seguida, es una sola grabación.
        public bool Grabar(Grabacion g)
        {
            if (cinta.Exists(x => x.dia == g.dia && Mathf.Abs(x.hora - g.hora) < 0.1f && x.que == g.que)) return false;
            cinta.Add(g);
            if (cinta.Count > Maximo) cinta.RemoveAt(0);
            return true;
        }

        public bool HayPrueba(Vector3 punto) => cinta.Exists(g => g.grave && (g.punto - punto).sqrMagnitude < Cerca * Cerca);

        /// Lo que descubre la directora al revisarla. Cada cosa, una sola vez.
        public List<Grabacion> Revisar()
        {
            var r = cinta.FindAll(g => g.grave && !g.revisada);
            foreach (var g in cinta) g.revisada = true;
            return r;
        }

        public void Borrar(Grabacion g) => cinta.Remove(g);
        public void BorrarTodo() => cinta.Clear();

        /// ¿Tocó revisar en ese tramo? Entre semana. Horas absolutas (el día 1 es lunes).
        public static bool TocaRevisar(float antes, float ahora)
        {
            for (int dia = Mathf.FloorToInt(antes / 24f); dia <= Mathf.FloorToInt(ahora / 24f); dia++)
                if ((dia - 1) % 7 < 5 && antes < dia * 24f + HoraDeRevision && dia * 24f + HoraDeRevision <= ahora) return true;
            return false;
        }
    }
}
