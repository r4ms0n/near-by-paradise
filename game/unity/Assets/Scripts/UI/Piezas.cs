using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nbp
{
    /// <summary>Texto con la letra de cartel: separa bien las palabras, que Ranchers trae muy juntas.</summary>
    public class Letra : Text
    {
        public override string text { get => base.text; set => base.text = value?.Replace(" ", "  "); }
    }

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

    /// <summary>
    /// Botón de acción: una placa de rótulo, pintada de color con su filete crema y las letras con sombra, y una corcholata con el icono clavada en
    /// la punta. Mide lo que pide su texto.
    /// </summary>
    public class Pastilla : MonoBehaviour
    {
        RectTransform rt;
        Text texto;
        Image cuerpo, icono, tapa;
        float alto;
        string puesto;

        public string Texto => puesto;

        public static Pastilla Crear(string nombre, Transform padre, float alto, Color color, Color corcholata, Action alTocar)
        {
            var p = new GameObject(nombre, typeof(RectTransform)).AddComponent<Pastilla>();
            p.transform.SetParent(padre, false);
            p.alto = alto;
            p.rt = (RectTransform)p.transform;
            p.rt.anchorMin = p.rt.anchorMax = new Vector2(1, 0);
            p.rt.pivot = new Vector2(1, 0.5f);
            float baja = alto * 0.82f;                          // la placa es más baja que la corcholata
            Image Capa(string n, Sprite s, Color c, float dx = 0f, float dy = 0f)
            {
                var i = Hud.Imagen(n, p.transform, s, c);
                i.type = Image.Type.Sliced;
                i.pixelsPerUnitMultiplier = 128f / baja;
                i.rectTransform.anchorMin = new Vector2(0, 0.5f);
                i.rectTransform.anchorMax = new Vector2(1, 0.5f);
                i.rectTransform.offsetMin = new Vector2(dx, -baja / 2f + dy);
                i.rectTransform.offsetMax = new Vector2(dx - alto * 0.28f, baja / 2f + dy);
                return i;
            }
            Capa("Sombra", Graficos.Placa(), new Color(0.05f, 0.03f, 0.04f, 0.55f), 5f, -6f);
            p.cuerpo = Capa("Cuerpo", Graficos.Placa(), color);
            p.cuerpo.raycastTarget = true;
            Capa("Filete", Graficos.Filete(), Graficos.Hueso);
            p.tapa = Ficha.Tapa(p.transform, corcholata, alto * 1.12f, out p.icono);
            Hud.Centrar(p.tapa.rectTransform, new Vector2(1, 0.5f), new Vector2(-alto * 0.52f, 0), Vector2.one * alto * 1.12f);
            p.texto = Hud.Texto(p.transform, Mathf.RoundToInt(alto * 0.36f), Graficos.Hueso, titulo: true);
            p.texto.alignment = TextAnchor.MiddleCenter;
            Hud.Relieve(p.texto, alto * 0.035f);
            var boton = p.gameObject.AddComponent<Button>();
            boton.targetGraphic = p.cuerpo;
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
            if (color != null && cuerpo.color != color.Value) cuerpo.color = color.Value;
            if (que == puesto) return;
            puesto = que;
            texto.text = Graficos.Suelto(que);
            icono.sprite = Graficos.Icono(Graficos.IconoDe(que));
            float cabe = 430f, pide = texto.preferredWidth + 2f;
            float ancho = Mathf.Min(pide, cabe);
            rt.sizeDelta = new Vector2(ancho + alto * 1.72f, alto);
            Hud.Centrar(texto.rectTransform, new Vector2(1, 0.5f), new Vector2(-alto * 1.17f - ancho / 2f, 0), new Vector2(ancho, alto));
            texto.fontSize = Mathf.RoundToInt(alto * (pide > cabe ? 0.28f : 0.36f));       // si no cabe en un renglón, dos más chicos
        }

        public void Altura(float y) => rt.anchoredPosition = Vector2.MoveTowards(rt.anchoredPosition, new Vector2(-44f, y), Mathf.Abs(rt.anchoredPosition.y - y) > 300f ? 9999f : Time.unscaledDeltaTime * 1400f);
        public float Alto => alto;
    }

    /// <summary>Botón chico: una corcholata con su icono y, si hace falta, su nombre abajo. Puede vaciarse por dentro (el de correr).</summary>
    public class Ficha : MonoBehaviour
    {
        public Image Cuerpo { get; private set; }
        public Image Icono { get; private set; }
        public Text Nombre { get; private set; }
        public Button Boton { get; private set; }
        /// Lo que le queda, pintado por dentro de abajo hacia arriba.
        public Image Lleno { get; private set; }

        /// La corcholata sola: orilla con dientes, centro pintado e icono.
        internal static Image Tapa(Transform padre, Color color, float lado, out Image icono)
        {
            var t = Hud.Imagen("Corcholata", padre, Graficos.Corcholata(), color);
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0.05f, 0.03f, 0.04f, 0.55f);
            t.GetComponent<Shadow>().effectDistance = new Vector2(3f, -5f);
            var d = Hud.Imagen("Dobleces", t.transform, Graficos.Dobleces(), Color.white);
            Graficos.Llenar(d.rectTransform);
            icono = Hud.Imagen("Icono", t.transform, null, Color.white);
            Graficos.Llenar(icono.rectTransform, lado * 0.245f);
            return t;
        }

        public static Ficha Crear(string nombre, Transform padre, Vector2 ancla, Vector2 pos, float lado, Color color, string icono, string etiqueta, Action alTocar)
        {
            var f = new GameObject(nombre, typeof(RectTransform)).AddComponent<Ficha>();
            f.transform.SetParent(padre, false);
            Hud.Centrar((RectTransform)f.transform, ancla, pos, new Vector2(lado, lado));
            f.Cuerpo = Tapa(f.transform, color, lado, out var ic);
            Graficos.Llenar(f.Cuerpo.rectTransform);
            f.Cuerpo.raycastTarget = true;
            f.Icono = ic;
            ic.sprite = Graficos.Icono(icono);
            if (etiqueta != null)
            {
                f.Nombre = Hud.Texto(f.transform, 25, Graficos.Hueso, titulo: true);
                f.Nombre.text = etiqueta;
                f.Nombre.horizontalOverflow = HorizontalWrapMode.Overflow;
                Hud.Centrar(f.Nombre.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -18), new Vector2(lado * 1.7f, 34));
                Hud.Contorno(f.Nombre);
            }
            f.Boton = f.gameObject.AddComponent<Button>();
            f.Boton.targetGraphic = f.Cuerpo;
            f.Boton.transition = Selectable.Transition.None;
            f.Boton.onClick.AddListener(() => alTocar());
            f.gameObject.AddComponent<Pulsar>();
            return f;
        }

        public Ficha QueSeVacia(Color color)
        {
            Lleno = Hud.Imagen("Lleno", Cuerpo.transform, Graficos.Circulo(), color);
            Lleno.transform.SetSiblingIndex(0);                       // debajo de los dobleces y del icono
            Graficos.Llenar(Lleno.rectTransform, ((RectTransform)transform).sizeDelta.x * 0.105f);
            Lleno.type = Image.Type.Filled;
            Lleno.fillMethod = Image.FillMethod.Vertical;
            Lleno.fillOrigin = (int)Image.OriginVertical.Bottom;
            return this;
        }
    }
}
