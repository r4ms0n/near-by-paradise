using System;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// La caldera de la alberca (sin escena, para probarlo): apagada, tibia o caliente. El agua tarda en subir y más en bajar. En caliente va
    /// juntando presión: si nadie la purga, brinca la válvula de seguridad y se apaga sola.
    /// </summary>
    [Serializable]
    public class Caldera
    {
        public const int Apagada = 0, Tibia = 1, Caliente = 2;
        public const float Fria = 22f, Caldo = 35f;
        const float SubePorHora = 4f, BajaPorHora = 1.2f, PresionPorHora = 0.25f;

        public int nivel = Tibia;
        public float temperatura = 28f;
        /// De 0 a 1.
        public float presion = 0.2f;

        public static string Nombre(int n) => n switch { Caliente => "caliente", Tibia => "tibia", _ => "apagada" };
        static float Meta(int n) => n switch { Caliente => 39f, Tibia => 29f, _ => 18f };

        public void Girar() => nivel = (nivel + 1) % 3;
        public void Purgar() => presion = 0f;

        /// Devuelve si brincó la válvula de seguridad.
        public bool Avanzar(float horas, bool corriente)
        {
            if (horas <= 0f) return false;
            int n = corriente ? nivel : Apagada;
            float meta = Meta(n);
            temperatura = Mathf.MoveTowards(temperatura, meta, (temperatura < meta ? SubePorHora : BajaPorHora) * horas);
            float reposo = n == Apagada ? 0f : 0.2f;
            presion = n == Caliente ? presion + PresionPorHora * horas : Mathf.MoveTowards(presion, reposo, 0.5f * horas);
            if (presion < 1f) return false;
            presion = 0f;
            nivel = Apagada;
            return true;
        }

        /// Lo que siente la maestra al meterse.
        public string AlEntrar => temperatura < Fria ? "¡Está helada! Alguien apagó la caldera." : temperatura > Caldo ? "¡Parece caldo! Le subieron a la caldera." : null;
    }
}
