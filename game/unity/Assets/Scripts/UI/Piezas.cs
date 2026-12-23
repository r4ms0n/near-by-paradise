using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>Se hunde un poco al tocarlo y regresa con un rebote corto.</summary>
    public class Pulsar : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float meta = 1f, escala = 1f, impulso;

        public void OnPointerDown(PointerEventData e) => meta = 0.90f;
        public void OnPointerUp(PointerEventData e) => meta = 1f;
        public void OnPointerExit(PointerEventData e) => meta = 1f;
        /// Entra creciendo (al aparecer un botón).
        public void Brotar() { escala = 0.80f; impulso = 0f; }
        void OnDisable() { meta = escala = 1f; impulso = 0f; transform.localScale = Vector3.one; }

        void Update()
        {
            if (Mathf.Abs(meta - escala) < 0.001f && Mathf.Abs(impulso) < 0.01f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            impulso += ((meta - escala) * 520f - impulso * 30f) * dt;
            escala += impulso * dt;
            transform.localScale = Vector3.one * escala;
        }
    }

    /// <summary>Botón de acción: una pastilla de vidrio oscuro con lo que hace y, en la punta, su icono en una ficha de color. Mide lo que pide su texto.</summary>
    public class Pastilla : MonoBehaviour
    {
        RectTransform rt;
        Text texto;
        Image ficha, icono;
        Image[] capas;
        float alto;
        string puesto;

        public string Texto => puesto;

        public static Pastilla Crear(string nombre, Transform padre, float alto, Color color, Color tinta, Action alTocar)
        {
            var p = new GameObject(nombre, typeof(RectTransform)).AddComponent<Pastilla>();
            p.transform.SetParent(padre, false);
            p.alto = alto;
            p.rt = (RectTransform)p.transform;
            p.rt.anchorMin = p.rt.anchorMax = new Vector2(1, 0);
            p.rt.pivot = new Vector2(1, 0.5f);
            Image Capa(string n, Sprite s, Color c, float fuera = 0f)
            {
                var i = Hud.Imagen(n, p.transform, s, c);
                Graficos.Llenar(i.rectTransform, -fuera);
                Graficos.Encapsular(i, alto + fuera * 2f);
                return i;
            }
            var sombra = Capa("Sombra", Graficos.Sombra(), new Color(0, 0, 0, 0.42f), 16f);
            sombra.rectTransform.anchoredPosition += Vector2.down * 5f;
            var cuerpo = Capa("Cuerpo", Graficos.Capsula(), Graficos.Noche);
            cuerpo.raycastTarget = true;
            Capa("Brillo", Graficos.BrilloCapsula(), new Color(1, 1, 1, 0.55f));
            float d = alto - 14f;
            p.ficha = Hud.Imagen("Ficha", p.transform, Graficos.Circulo(), color);
            Hud.Centrar(p.ficha.rectTransform, new Vector2(1, 0.5f), new Vector2(-alto / 2f, 0), new Vector2(d, d));
            var b = Hud.Imagen("BrilloFicha", p.ficha.transform, Graficos.BrilloCapsula(), new Color(1, 1, 1, 0.9f));
            Graficos.Llenar(b.rectTransform);
            p.icono = Hud.Imagen("Icono", p.ficha.transform, null, tinta);
            Graficos.Llenar(p.icono.rectTransform, d * 0.21f);
            p.texto = Hud.Texto(p.transform, Mathf.RoundToInt(alto * 0.36f), Color.white, titulo: true);
            p.texto.alignment = TextAnchor.MiddleRight;
            var boton = p.gameObject.AddComponent<Button>();
            boton.targetGraphic = cuerpo;
            boton.transition = Selectable.Transition.None;
            boton.onClick.AddListener(() => alTocar());
            p.gameObject.AddComponent<Pulsar>();
            return p;
        }

        /// null = no hay nada que hacer: se esconde.
        public void Poner(string que, Color? color = null)
        {
            bool si = que != null;
            if (gameObject.activeSelf != si) { gameObject.SetActive(si); if (si) GetComponent<Pulsar>().Brotar(); }
            if (!si) return;
            if (color != null && ficha.color != color.Value) ficha.color = color.Value;
            if (que == puesto) return;
            puesto = que;
            texto.text = Graficos.Suelto(que);
            icono.sprite = Graficos.Icono(Graficos.IconoDe(que));
            float cabe = 430f, pide = texto.preferredWidth + 2f;
            float ancho = Mathf.Min(pide, cabe);
            rt.sizeDelta = new Vector2(ancho + alto + alto * 0.44f, alto);
            Hud.Centrar(texto.rectTransform, new Vector2(1, 0.5f), new Vector2(-alto - 10f - ancho / 2f, 0), new Vector2(ancho, alto));
            texto.fontSize = Mathf.RoundToInt(alto * (pide > cabe ? 0.28f : 0.36f));       // si no cabe en un renglón, dos más chicos
        }

        public void Altura(float y) => rt.anchoredPosition = Vector2.MoveTowards(rt.anchoredPosition, new Vector2(-44f, y), Mathf.Abs(rt.anchoredPosition.y - y) > 300f ? 9999f : Time.unscaledDeltaTime * 1400f);
        public float Alto => alto;
    }

    /// <summary>Botón chico: una escuadra de orillas suaves con su icono y, si hace falta, su nombre abajo.</summary>
    public class Ficha : MonoBehaviour
    {
        public Image Cuerpo { get; private set; }
        public Image Icono { get; private set; }
        public Text Nombre { get; private set; }
        public Button Boton { get; private set; }

        public static Ficha Crear(string nombre, Transform padre, Vector2 ancla, Vector2 pos, float lado, Color color, string icono, string etiqueta, Action alTocar)
        {
            var f = new GameObject(nombre, typeof(RectTransform)).AddComponent<Ficha>();
            f.transform.SetParent(padre, false);
            Hud.Centrar((RectTransform)f.transform, ancla, pos, new Vector2(lado, lado));
            var s = Hud.Imagen("Sombra", f.transform, Graficos.Sombra(), new Color(0, 0, 0, 0.40f));
            Graficos.Llenar(s.rectTransform, -lado * 0.17f);
            s.rectTransform.anchoredPosition = Vector2.down * 4f;
            f.Cuerpo = Hud.Imagen("Cuerpo", f.transform, Graficos.Escuadra(), color);
            Graficos.Llenar(f.Cuerpo.rectTransform);
            f.Cuerpo.raycastTarget = true;
            var b = Hud.Imagen("Brillo", f.transform, Graficos.BrilloEscuadra(), new Color(1, 1, 1, 0.75f));
            Graficos.Llenar(b.rectTransform);
            f.Icono = Hud.Imagen("Icono", f.transform, Graficos.Icono(icono), Color.white);
            Graficos.Llenar(f.Icono.rectTransform, lado * 0.23f);
            if (etiqueta != null)
            {
                f.Nombre = Hud.Texto(f.transform, 25, Color.white, titulo: true);
                f.Nombre.text = etiqueta;
                f.Nombre.horizontalOverflow = HorizontalWrapMode.Overflow;
                Hud.Centrar(f.Nombre.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -20), new Vector2(lado * 1.7f, 34));
                Hud.Contorno(f.Nombre);
            }
            f.Boton = f.gameObject.AddComponent<Button>();
            f.Boton.targetGraphic = f.Cuerpo;
            f.Boton.transition = Selectable.Transition.None;
            f.Boton.onClick.AddListener(() => alTocar());
            f.gameObject.AddComponent<Pulsar>();
            return f;
        }
    }
}
