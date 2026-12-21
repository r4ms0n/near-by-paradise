using UnityEngine;

namespace Nbp
{
    /// <summary>Sonidos generados por código (sin archivos ni licencias): agua corriendo.</summary>
    public static class Sonidos
    {
        static AudioClip agua;

        public static AudioClip Agua()
        {
            if (agua != null) return agua;
            const int frecuencia = 22050;
            int n = frecuencia * 2;
            var datos = new float[n];
            var azar = new System.Random(3);
            float filtrado = 0, lento = 0;
            for (int i = 0; i < n; i++)
            {
                float ruido = (float)(azar.NextDouble() * 2 - 1);
                filtrado += (ruido - filtrado) * 0.35f;          // quita lo más agudo
                lento += ((float)azar.NextDouble() - lento) * 0.0008f; // ondulación del chorro
                datos[i] = filtrado * (0.35f + lento * 0.5f);
            }
            // cruce suave entre el final y el inicio para que el bucle no truene
            int cruce = frecuencia / 10;
            for (int i = 0; i < cruce; i++)
            {
                float t = i / (float)cruce;
                datos[i] = datos[i] * t + datos[n - cruce + i] * (1 - t);
            }
            agua = AudioClip.Create("agua", n - cruce, 1, frecuencia, false);
            agua.SetData(datos, 0);
            return agua;
        }
    }
}
