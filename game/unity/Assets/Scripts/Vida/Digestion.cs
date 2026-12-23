using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>De qué se trata cada travesura del cuerpo, para saber cuánto gasta.</summary>
    public enum Gasto { Piso, Prenda, Papel, Taza }

    /// <summary>
    /// Lo que pasa con lo que come la maestra. Lo amarillo llega como a la hora de haberlo tomado y lo café, a las tres; cada comida suma además
    /// riesgo de diarrea, y al rato se tira el dado. No depende de la escena ni del reloj: solo se le dice cuántas horas del juego pasaron.
    /// </summary>
    [Serializable]
    public class Digestion
    {
        public const float Lleno = 100f;
        /// Horas del juego en las que va llegando cada cosa, desde que se come.
        public const float AmarilloDesde = 0.75f, AmarilloHasta = 1.25f, CafeDesde = 2.5f, CafeHasta = 3.5f, Dado = 1.5f;
        /// Con menos que esto no sale nada.
        public const float Minimo = 8f;
        public const float HambrePorHora = 5f, AlivioPorHora = 4f, Hambrienta = 10f;
        /// Revolver dos cosas pesadas en menos de dos horas cae peor que la suma.
        public const float Revoltura = 10f, HorasDeRevoltura = 2f;
        /// Papaya o café sin nada de comida en la panza.
        public const float EnAyunas = 20f;
        /// Con todo así de lleno, lo que sale es una catástrofe.
        public const float Reboza = 95f;

        /// Los gases: cuánto se sosiegan por hora, con cuántos ya se escapa uno y cuánto alivia cada uno.
        public const float SosiegoPorHora = 5f, Inflada = 15f, AlivioPedo = 8f, DuracionGas = 0.4f;

        /// Algo que comió y todavía no termina de bajar.
        [Serializable]
        public class Porcion { public string id; public float edad, amarillo, cafe, riesgo; public bool tirada; }

        public float comida = 70f, amarillo = 30f, cafe = 20f, riesgo, gases;
        /// Horas que faltan para que se le salga otro.
        public float proximoGas;
        public bool diarrea;
        public List<Porcion> enCamino = new();

        /// La diarrea ya empezó y falta que salga.
        public bool Suelta => diarrea;
        public bool ConHambre => comida < Hambrienta;

        public void Comer(Platillo p)
        {
            comida = Mathf.Min(Lleno, comida + p.llena);
            float extra = p.riesgo;
            if (EstaEnAyunas(p)) extra += EnAyunas;
            if (p.riesgo > 0f && enCamino.Exists(x => x.riesgo > 0f && x.id != p.id && x.edad < HorasDeRevoltura)) extra += Revoltura;
            riesgo = Mathf.Min(Lleno, riesgo + extra);
            if (gases < Inflada) proximoGas = DuracionGas;                    // tarda un poco en hacer efecto
            gases = Mathf.Min(Lleno, gases + p.gas + extra * 0.7f);
            enCamino.Add(new Porcion { id = p.id, amarillo = p.amarillo, cafe = p.cafe, riesgo = extra });
        }

        /// Algo que afloja el estómago y ninguna comida de verdad en las últimas horas.
        public bool EstaEnAyunas(Platillo p) => p.laxante && !enCamino.Exists(x => x.edad < HorasDeRevoltura && Menu.Por(x.id) is { Asienta: true });

        /// Las tres barras hasta el tope.
        public bool Catastrofe => amarillo >= Reboza && cafe >= Reboza && riesgo >= Reboza;

        /// Después de la catástrofe no queda nada.
        public void Vaciar()
        {
            Soltar();
            amarillo = 0f;
            foreach (var p in enCamino) p.amarillo = 0f;
        }

        static float Llegado(float edad, float desde, float hasta) => Mathf.Clamp01((edad - desde) / (hasta - desde));

        /// Pasa el tiempo. dado() da un número de 0 a 1: solo se tira cuando a una comida riesgosa le toca.
        public void Avanzar(float horas, Func<double> dado)
        {
            if (horas <= 0f) return;
            comida = Mathf.Max(0f, comida - HambrePorHora * horas);
            foreach (var p in enCamino)
            {
                float antes = p.edad;
                p.edad += horas;
                amarillo = Mathf.Min(Lleno, amarillo + p.amarillo * (Llegado(p.edad, AmarilloDesde, AmarilloHasta) - Llegado(antes, AmarilloDesde, AmarilloHasta)));
                cafe = Mathf.Min(Lleno, cafe + p.cafe * (Llegado(p.edad, CafeDesde, CafeHasta) - Llegado(antes, CafeDesde, CafeHasta)));
                if (p.tirada || p.edad < Dado) continue;
                p.tirada = true;
                if (p.riesgo <= 0f || diarrea) continue;
                if (dado() < riesgo / Lleno) diarrea = true;
                else riesgo = Mathf.Max(0f, riesgo - p.riesgo * 0.5f);         // la libró: parte del susto ya pasó
            }
            enCamino.RemoveAll(p => p.edad >= CafeHasta);
            if (!diarrea) riesgo = Mathf.Max(0f, riesgo - AlivioPorHora * horas);
        }

        /// Cada cuánto se le sale uno: mientras más inflada, más seguido (de una hora a diez minutos).
        public static float CadaCuanto(float gases) => Mathf.Lerp(1f, 0.17f, gases / Lleno);

        /// Pasa el tiempo para los gases. Devuelve si se le salió uno.
        public bool Inflar(float horas)
        {
            if (horas <= 0f) return false;
            gases = Mathf.Max(0f, gases - SosiegoPorHora * horas);
            if (gases < Inflada) return false;
            if ((proximoGas -= horas) > 0f) return false;
            gases -= AlivioPedo;
            proximoGas = CadaCuanto(gases);
            return true;
        }

        public float De(EstadoPapel que) => que == EstadoPapel.Popo ? cafe : amarillo;
        public bool Alcanza(EstadoPapel que) => De(que) >= Minimo;

        /// Qué parte de lo acumulado se va en cada cosa.
        static float Parte(Gasto g) => g switch { Gasto.Piso => 0.6f, Gasto.Prenda => 0.4f, Gasto.Papel => 0.25f, _ => 1f };

        /// Lo que saldría ahora (0 si no alcanza).
        public float Saldria(EstadoPapel que, Gasto g)
        {
            float hay = De(que);
            return hay < Minimo ? 0f : Mathf.Max(Minimo, hay * Parte(g));
        }

        /// Gasta la barra y devuelve cuánto salió: mientras más había, más sale.
        public float Gastar(EstadoPapel que, Gasto g)
        {
            float sale = Saldria(que, g);
            if (que == EstadoPapel.Popo) cafe -= sale; else amarillo -= sale;
            return sale;
        }

        /// De 0 (apenas) a 1 (lo más que puede salir en esa travesura).
        public static float Tamaño(float salio, Gasto g) => Mathf.InverseLerp(Minimo, Lleno * Parte(g), salio);

        /// El remedio del botiquín: baja el riesgo y los gases. Si ya empezó la diarrea, no hay remedio que valga.
        public void Remedio()
        {
            riesgo = Mathf.Max(0f, riesgo - 50f);
            gases = 0f;
        }

        /// Vomitó: se va lo que traía en la panza, y con eso el malestar.
        public void Devolver()
        {
            comida = Mathf.Max(0f, comida - 35f);
            riesgo = Mathf.Max(0f, riesgo - 60f);
            gases = 0f;
            enCamino.Clear();
        }

        /// Salió la diarrea: se lleva todo lo café, casi todo lo amarillo y lo que venía en camino.
        public void Soltar()
        {
            diarrea = false;
            riesgo = 0f;
            cafe = 0f;
            amarillo *= 0.3f;
            foreach (var p in enCamino) { p.cafe = 0f; p.riesgo = 0f; }
        }
    }

    /// <summary>Los retortijones (sin escena, para probarlo): cuánto aguanta y qué tan seguido le dan.</summary>
    public static class Retortijon
    {
        /// Segundos reales para llegar a un baño: alcanza desde cualquier parte del kinder, si no se distrae.
        public const float Limite = 50f;
        /// Cuántos segundos pasan entre uno y otro: cada vez más seguidos.
        public static float Cada(float queda) => Mathf.Lerp(3f, 9f, Mathf.Clamp01(queda / Limite));
        /// De 0 a 1: qué tan fuerte suena y sacude.
        public static float Fuerza(float queda) => Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(queda / Limite));
        /// Cuánto camina mientras le da uno (se dobla).
        public const float Freno = 0.45f, Dura = 0.9f;
    }
}
