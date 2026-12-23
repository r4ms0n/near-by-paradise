using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>La tarjeta de cuando se descubre algo: el dibujo, qué pasó y qué se puede hacer desde ahora. Espera a que no haya nada más en pantalla.</summary>
    public class Descubrimiento : MonoBehaviour
    {
        struct Carta { public string dibujo, titulo, texto, premio; public float desde; }

        readonly Queue<Carta> cartas = new();
        CanvasGroup velo;
        RectTransform tarjeta;
        Image dibujo, disco;
        Text titulo, texto, premio;
        Action alAbrir, alCerrar;
        float vista;

        public bool Abierta { get; private set; }

        public static Descubrimiento Crear(Transform padre, Action alAbrir, Action alCerrar)
        {
            var fondo = Hud.Imagen("Descubrimiento", padre, null, new Color(0.02f, 0.02f, 0.05f, 0.72f));
            fondo.raycastTarget = true;
            Graficos.Llenar(fondo.rectTransform);
            var d = fondo.gameObject.AddComponent<Descubrimiento>();
            d.alAbrir = alAbrir;
            d.alCerrar = alCerrar;
            d.velo = fondo.gameObject.AddComponent<CanvasGroup>();
            var t = Hud.Imagen("Tarjeta", fondo.transform, Graficos.Redondeado(), new Color(0.10f, 0.11f, 0.18f, 0.98f));
            t.type = Image.Type.Sliced;
            d.tarjeta = t.rectTransform;
            Hud.Centrar(d.tarjeta, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1360, 700));
            d.disco = Hud.Imagen("Disco", t.transform, Graficos.Circulo(), Graficos.Sol);
            Hud.Centrar(d.disco.rectTransform, new Vector2(0, 0.5f), new Vector2(270, 0), new Vector2(380, 380));
            d.dibujo = Hud.Imagen("Dibujo", t.transform, null, Color.white);
            d.dibujo.preserveAspect = true;
            d.titulo = Hud.Texto(t.transform, 66, Graficos.Sol, titulo: true);
            d.titulo.alignment = TextAnchor.LowerLeft;
            Hud.Centrar(d.titulo.rectTransform, new Vector2(0, 1), new Vector2(910, -120), new Vector2(780, 160));
            d.texto = Hud.Texto(t.transform, 30, new Color(1, 1, 1, 0.90f));
            d.texto.alignment = TextAnchor.UpperLeft;
            d.texto.lineSpacing = 1.12f;
            Hud.Centrar(d.texto.rectTransform, new Vector2(0, 1), new Vector2(910, -360), new Vector2(780, 280));
            d.premio = Hud.Texto(t.transform, 32, Graficos.Verde, titulo: true);
            d.premio.alignment = TextAnchor.MiddleLeft;
            Hud.Centrar(d.premio.rectTransform, new Vector2(0, 0), new Vector2(910, 158), new Vector2(780, 60));
            var seguir = Hud.Boton("Seguir", t.transform, new Vector2(1, 0), new Vector2(-170, 80), new Vector2(240, 88), Graficos.Sol, out var ts, 38);
            ts.text = "Seguir";
            ts.color = Graficos.Tinta;
            seguir.onClick.AddListener(d.Cerrar);
            fondo.gameObject.SetActive(false);
            return d;
        }

        /// segundos = cuánto esperar antes de mostrarla, para que se alcance a ver lo que pasó.
        public void Encolar(string dibujo, string titulo, string texto, string premio, float segundos) =>
            cartas.Enqueue(new Carta { dibujo = dibujo, titulo = titulo, texto = texto, premio = premio, desde = Time.time + segundos });

        /// Lo llama el Hud en cada cuadro.
        public void Revisar(bool libre)
        {
            if (Abierta)
            {
                vista = Mathf.MoveTowards(vista, 1f, Time.unscaledDeltaTime * 3.5f);
                velo.alpha = vista;
                float k = 1f - Mathf.Pow(1f - vista, 3f);
                tarjeta.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, k);
                dibujo.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.6f) * 3f);
                return;
            }
            if (!libre || cartas.Count == 0 || Time.time < cartas.Peek().desde) return;
            var c = cartas.Dequeue();
            bool esIcono = c.dibujo != "manual";
            dibujo.sprite = Graficos.Icono(c.dibujo);
            dibujo.color = esIcono ? Graficos.Tinta : Color.white;
            Hud.Centrar(dibujo.rectTransform, new Vector2(0, 0.5f), new Vector2(270, 0), esIcono ? new Vector2(230, 230) : new Vector2(430, 560));
            titulo.text = Graficos.Suelto(c.titulo);
            texto.text = c.texto;
            premio.text = Graficos.Suelto(c.premio);
            vista = velo.alpha = 0f;
            Abierta = true;
            gameObject.SetActive(true);
            alAbrir();
            Debug.Log($"[NBP] descubrimiento: {c.titulo}");
        }

        public void Cerrar()
        {
            if (!Abierta) return;
            Abierta = false;
            gameObject.SetActive(false);
            alCerrar();
        }
    }
}
