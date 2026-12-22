using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El agua del kinder (sin escena, para probarlo): dos tinacos que se gastan con el uso y se llenan con la bomba, que se detiene sola al
    /// llenarse. Cada uno tiene su llave de paso. También lleva qué tan turbia está la alberca cuando su filtro no trabaja.
    /// </summary>
    [Serializable]
    public class Tinacos
    {
        public const string Banos = "banos", Alberca = "alberca";
        /// Lo que gasta cada cosa, en por ciento del tinaco: por descarga, y por segundo de llave o regadera abierta.
        public const float Descarga = 2f, Llave = 0.25f, Regadera = 0.6f;
        /// Por hora del juego: lo que usan los niños en horario de clases y lo que sube con la bomba.
        public const float EscuelaPorHora = 4f, BombaPorHora = 90f;
        /// Debajo de esto conviene prender la bomba.
        public const float Bajo = 20f;
        /// Lavar el filtro a contracorriente aclara de golpe, pero gasta agua.
        public const float LavadoAclara = 0.35f, LavadoGasta = 8f;
        const float SeEnturbiaEn = 30f, SeAclaraEn = 8f;

        public float banos = 78f, alberca = 84f;
        /// 0 = transparente, 1 = verde.
        public float turbia;
        /// Llaves de paso cerradas: de ese tinaco no sale ni entra agua.
        public List<string> cerradas = new();

        public float De(string cual) => cual == Alberca ? alberca : banos;
        public bool Cerrada(string cual) => cerradas.Contains(cual);
        public bool Hay(string cual) => De(cual) > 0.5f && !Cerrada(cual);
        /// No le cabe más a ninguno de los que están recibiendo.
        public bool Llenos => (banos >= 99.9f || Cerrada(Banos)) && (alberca >= 99.9f || Cerrada(Alberca));

        /// La alberca y sus vestidores tienen su tinaco; todo lo demás sale del otro.
        public static string DeZona(string zona) => zona == Alberca ? Alberca : Banos;

        public void Girar(string cual) { if (!cerradas.Remove(cual)) cerradas.Add(cual); }

        public void Gastar(string cual, float cuanto)
        {
            if (cual == Alberca) alberca = Mathf.Max(0f, alberca - cuanto); else banos = Mathf.Max(0f, banos - cuanto);
        }

        public void LavarFiltro()
        {
            turbia = Mathf.Max(0f, turbia - LavadoAclara);
            Gastar(Alberca, LavadoGasta);
        }

        public void Avanzar(float horas, float horasDeClase, bool bomba, bool filtro)
        {
            if (horas <= 0f) return;
            if (!Cerrada(Banos)) banos = Mathf.Max(0f, banos - EscuelaPorHora * horasDeClase);
            turbia = Mathf.Clamp01(turbia + (filtro ? -horas / SeAclaraEn : horas / SeEnturbiaEn));
            if (!bomba) return;
            if (!Cerrada(Banos)) banos = Mathf.Min(100f, banos + BombaPorHora * horas);
            if (!Cerrada(Alberca)) alberca = Mathf.Min(100f, alberca + BombaPorHora * horas);
        }
    }
}
