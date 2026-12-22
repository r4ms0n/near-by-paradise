using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>Ventana con un título y renglones; cada renglón puede traer un botón. La usan el menú de la cafetería y el expediente.</summary>
    public class PanelLista : MonoBehaviour
    {
        public struct Renglon { public string titulo, detalle, boton; public Action alTocar; public bool apagado; }

        const float Ancho = 1240f, Alto = 100f;
        RectTransform hoja;
        Text titulo;
        readonly List<GameObject> filas = new();

        public bool Abierto => gameObject.activeSelf;

        public static PanelLista Crear(Transform padre, Action alCerrar)
        {
            var velo = Hud.Imagen("PanelLista", padre, null, new Color(0, 0, 0, 0.45f));
            velo.raycastTarget = true;
            Graficos.Llenar(velo.rectTransform);
            var p = velo.gameObject.AddComponent<PanelLista>();
            var hoja = Hud.Imagen("Hoja", velo.transform, Graficos.Redondeado(), Graficos.Crema);
            hoja.type = Image.Type.Sliced;
            p.hoja = hoja.rectTransform;
            p.titulo = Hud.Texto(hoja.transform, 40, Graficos.Tinta);
            p.titulo.fontStyle = FontStyle.Bold;
            p.titulo.alignment = TextAnchor.MiddleLeft;
            Hud.Centrar(p.titulo.rectTransform, new Vector2(0.5f, 1), new Vector2(-70, -66), new Vector2(Ancho - 260, 80));
            var cerrar = Hud.Boton("Cerrar", hoja.transform, new Vector2(1, 1), new Vector2(-130, -66), new Vector2(200, 84), Graficos.Fresa, out var t, 32);
            t.text = "Cerrar";
            cerrar.onClick.AddListener(() => alCerrar());
            p.gameObject.SetActive(false);
            return p;
        }

        public void Mostrar(string encabezado, IReadOnlyList<Renglon> renglones)
        {
            foreach (var f in filas) Destroy(f);
            filas.Clear();
            titulo.text = encabezado;
            Hud.Centrar(hoja, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Ancho, 150 + renglones.Count * Alto));
            for (int i = 0; i < renglones.Count; i++)
            {
                var r = renglones[i];
                var fila = Hud.Imagen("Renglon", hoja, null, i % 2 == 0 ? new Color(0.17f, 0.18f, 0.26f, 0.06f) : Color.clear);
                Hud.Centrar(fila.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -120 - Alto * (i + 0.5f)), new Vector2(Ancho - 60, Alto));
                filas.Add(fila.gameObject);
                float ancho = Ancho - (r.boton != null ? 350 : 100);
                var a = Hud.Texto(fila.transform, 32, r.apagado ? new Color(0.17f, 0.18f, 0.26f, 0.68f) : Graficos.Tinta);
                a.fontStyle = FontStyle.Bold;
                a.text = r.titulo;
                var b = Hud.Texto(fila.transform, 25, new Color(0.17f, 0.18f, 0.26f, r.apagado ? 0.62f : 0.80f));
                b.text = r.detalle;
                foreach (var (texto, y) in new[] { (a, 21f), (b, -22f) })
                {
                    texto.alignment = TextAnchor.MiddleLeft;
                    Hud.Centrar(texto.rectTransform, new Vector2(0, 0.5f), new Vector2(24 + ancho / 2, y), new Vector2(ancho, 44));
                }
                if (r.boton == null) continue;
                var boton = Hud.Boton("Boton", fila.transform, new Vector2(1, 0.5f), new Vector2(-125, 0), new Vector2(210, 80), r.apagado ? Color.gray : Graficos.Cielo, out var tb, 30);
                tb.text = r.boton;
                var hacer = r.alTocar;
                boton.onClick.AddListener(() => hacer());
            }
            gameObject.SetActive(true);
        }

        public void Cerrar() => gameObject.SetActive(false);
    }
}
