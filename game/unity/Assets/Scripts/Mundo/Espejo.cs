using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nbp
{
    /// <summary>
    /// Espejo que sí refleja. Una segunda cámara se para en el reflejo de los ojos de la maestra y dibuja el cuarto a través del marco, como
    /// si fuera una ventana; luego se voltea la imagen. Solo trabaja con ella cerca y de frente, para no gastar cuadros en el teléfono.
    /// </summary>
    public class Espejo : MonoBehaviour
    {
        [Tooltip("Material URP Unlit")]
        public Material material;
        [Tooltip("Hacia dónde da la cara del espejo")]
        public Vector3 frente = Vector3.forward;
        public float alcance = 3.6f;

        /// Puntos del lado más largo: suficiente para verse la cara sin gastar de más.
        const int Lado = 896;
        Camera reflejo;
        RenderTexture imagen;
        Material mat;
        Vector2 medio;
        Vector3 centro, derecha;
        public bool Activo => reflejo != null && reflejo.enabled;

        void Start()
        {
            var b = GetComponent<Renderer>().bounds;
            derecha = Vector3.Cross(Vector3.up, frente);           // de la cámara del reflejo, que mira hacia el cuarto
            medio = new Vector2(Mathf.Abs(Vector3.Dot(b.extents, derecha)), b.extents.y);
            centro = b.center + frente * (Mathf.Abs(Vector3.Dot(b.extents, frente)) + 0.004f);
            float mayor = Mathf.Max(medio.x, medio.y);
            imagen = new RenderTexture(Mathf.RoundToInt(Lado * medio.x / mayor), Mathf.RoundToInt(Lado * medio.y / mayor), 16) { name = "Espejo", antiAliasing = 2 };

            var luna = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(luna.GetComponent<Collider>());
            luna.name = "luna_espejo";
            luna.transform.SetParent(transform, true);
            luna.transform.SetPositionAndRotation(centro, Quaternion.LookRotation(-frente));
            luna.transform.localScale = new Vector3(medio.x * 2f, medio.y * 2f, 1f);
            mat = new Material(material);
            mat.SetTexture("_BaseMap", imagen);
            mat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
            mat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
            mat.SetColor("_BaseColor", new Color(0.93f, 0.95f, 0.95f));
            luna.GetComponent<Renderer>().sharedMaterial = mat;

            reflejo = new GameObject("CamaraEspejo").AddComponent<Camera>();
            reflejo.transform.SetParent(transform, true);
            reflejo.targetTexture = imagen;
            reflejo.depth = -10;
            reflejo.cullingMask = ~(1 << Capas.SoloOjos);
            reflejo.enabled = false;
            var datos = reflejo.gameObject.AddComponent<UniversalAdditionalCameraData>();
            datos.renderPostProcessing = false;
            datos.renderShadows = false;
        }

        void OnDestroy()
        {
            if (imagen != null) { reflejo.targetTexture = null; imagen.Release(); Destroy(imagen); }
            Destroy(mat);
        }

        void LateUpdate()
        {
            var ojos = Camera.main;
            if (ojos == null) return;
            var e = ojos.transform.position;
            float d = Vector3.Dot(e - centro, frente);
            bool ve = d > 0.12f && d < alcance && Vector3.Distance(e, centro) < alcance && Vector3.Dot(ojos.transform.forward, centro - e) > 0f;
            reflejo.enabled = ve;
            if (!ve) return;
            // los ojos, del otro lado del vidrio, viendo hacia el cuarto por el hueco del marco
            var otro = e - frente * (2f * d);
            reflejo.transform.SetPositionAndRotation(otro, Quaternion.LookRotation(frente));
            var c = centro - otro;
            float x = Vector3.Dot(c, derecha), y = c.y;
            reflejo.nearClipPlane = d;
            reflejo.farClipPlane = d + 9f;
            reflejo.projectionMatrix = Matrix4x4.Frustum(x - medio.x, x + medio.x, y - medio.y, y + medio.y, d, d + 9f);
        }
    }
}
