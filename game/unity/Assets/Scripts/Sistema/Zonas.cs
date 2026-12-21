using UnityEngine;

namespace Nbp
{
    /// <summary>Rectángulo en el piso (x, z de Unity) que ocupa una zona o una sala.</summary>
    [System.Serializable]
    public struct RectZona
    {
        public Vector2 min, max;

        public RectZona(Vector2 a, Vector2 b)
        {
            min = Vector2.Min(a, b);
            max = Vector2.Max(a, b);
        }

        public static RectZona Desde(Vector3 a, Vector3 b) => new RectZona(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        public bool Contiene(Vector2 p) => p.x >= min.x && p.x <= max.x && p.y >= min.y && p.y <= max.y;

        /// Distancia del punto al rectángulo (0 si está dentro).
        public float Distancia(Vector2 p)
        {
            float dx = Mathf.Max(min.x - p.x, 0f, p.x - max.x);
            float dz = Mathf.Max(min.y - p.y, 0f, p.y - max.y);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public Vector2 Centro => (min + max) * 0.5f;
        public float Area => (max.x - min.x) * (max.y - min.y);
    }

    public enum AccionZona { Nada, Cargar, Descargar }

    /// <summary>
    /// Cuándo cargar o descargar una zona según la distancia de la maestra. Se carga al acercarse a
    /// <c>radioCarga</c> y se descarga hasta alejarse más de <c>radioDescarga</c> (histéresis: si la maestra
    /// camina justo en el borde, la zona no se carga y descarga sin parar).
    /// </summary>
    public static class Zonas
    {
        public static AccionZona Decidir(float distancia, bool cargada, float radioCarga, float radioDescarga)
        {
            radioDescarga = Mathf.Max(radioDescarga, radioCarga);
            if (!cargada && distancia <= radioCarga) return AccionZona.Cargar;
            if (cargada && distancia > radioDescarga) return AccionZona.Descargar;
            return AccionZona.Nada;
        }

        /// Índice de la sala que contiene el punto; si hay varias encimadas gana la más pequeña. -1 si ninguna.
        public static int SalaEn(RectZona[] salas, Vector2 p)
        {
            int mejor = -1;
            for (int i = 0; i < salas.Length; i++)
                if (salas[i].Contiene(p) && (mejor < 0 || salas[i].Area < salas[mejor].Area)) mejor = i;
            return mejor;
        }
    }
}
