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

        const float AnchoSolo = 1240f, AnchoDoble = 880f, Alto = 100f;
        RectTransform hoja;
        Text titulo;
        GameObject cerrar;
        readonly List<GameObject> filas = new();

        public bool Abierto => gameObject.activeSelf;

        public static PanelLista Crear(Transform padre, Action alCerrar)
        {
            var velo = Hud.Imagen("PanelLista", padre, null, new Color(0.02f, 0.02f, 0.05f, 0.62f));
            velo.raycastTarget = true;
            Graficos.Llenar(velo.rectTransform);
            var p = velo.gameObject.AddComponent<PanelLista>();
            var hoja = Hud.Imagen("Hoja", velo.transform, Graficos.Redondeado(), new Color(0.085f, 0.095f, 0.155f, 0.97f));
            hoja.type = Image.Type.Sliced;
            p.hoja = hoja.rectTransform;
            p.titulo = Hud.Texto(hoja.transform, 48, Graficos.Sol, titulo: true);
            p.titulo.alignment = TextAnchor.MiddleLeft;
            Hud.Centrar(p.titulo.rectTransform, new Vector2(0.5f, 1), new Vector2(-70, -66), new Vector2(AnchoSolo - 260, 80));
            var cerrar = Hud.Boton("Cerrar", hoja.transform, new Vector2(1, 1), new Vector2(-130, -66), new Vector2(190, 74), Graficos.Fresa, out var t, 34);
            t.text = "Cerrar";
            cerrar.onClick.AddListener(() => alCerrar());
            p.cerrar = cerrar.gameObject;
            p.gameObject.SetActive(false);
            return p;
        }

        public void Mostrar(string encabezado, IReadOnlyList<Renglon> renglones, int columnas = 1, bool conCerrar = true)
        {
            cerrar.SetActive(conCerrar);
            foreach (var f in filas) Destroy(f);
            filas.Clear();
            titulo.text = Graficos.Suelto(encabezado);
            float Ancho = columnas > 1 ? AnchoDoble : AnchoSolo;
            int porColumna = Mathf.CeilToInt(renglones.Count / (float)columnas);
            Hud.Centrar(hoja, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Ancho * columnas, 150 + porColumna * Alto));
            for (int i = 0; i < renglones.Count; i++)
            {
                var r = renglones[i];
                int col = i / porColumna, fil = i % porColumna;
                var fila = Hud.Imagen("Renglon", hoja, Graficos.Redondeado(), new Color(1, 1, 1, 0.055f));
                fila.type = Image.Type.Sliced;
                Hud.Centrar(fila.rectTransform, new Vector2(0.5f, 1), new Vector2((col - (columnas - 1) * 0.5f) * Ancho, -120 - Alto * (fil + 0.5f)), new Vector2(Ancho - 60, Alto - 8));
                filas.Add(fila.gameObject);
                float ancho = Ancho - (r.boton != null ? 350 : 100);
                var a = Hud.Texto(fila.transform, 29, new Color(1, 1, 1, r.apagado ? 0.55f : 1f));
                a.text = r.titulo;
                var b = Hud.Texto(fila.transform, 25, new Color(1, 1, 1, r.apagado ? 0.45f : 0.72f));
                b.text = r.detalle;
                b.verticalOverflow = VerticalWrapMode.Truncate;
                b.resizeTextForBestFit = true;                    // si no cabe, letra más chica en vez de cortarlo
                b.resizeTextMinSize = 17;
                b.resizeTextMaxSize = 25;
                foreach (var (texto, y) in new[] { (a, 21f), (b, -22f) })
                {
                    texto.alignment = TextAnchor.MiddleLeft;
                    Hud.Centrar(texto.rectTransform, new Vector2(0, 0.5f), new Vector2(24 + ancho / 2, y), new Vector2(ancho, 44));
                }
                if (r.boton == null) continue;
                var boton = Hud.Boton("Boton " + r.titulo, fila.transform, new Vector2(1, 0.5f), new Vector2(-125, 0), new Vector2(200, 68), r.apagado ? new Color(0.34f, 0.35f, 0.42f) : Graficos.Cielo, out var tb, 30);
                tb.text = r.boton;
                var hacer = r.alTocar;
                boton.onClick.AddListener(() => hacer());
            }
            gameObject.SetActive(true);
        }

        public void Cerrar() => gameObject.SetActive(false);
    }
}
