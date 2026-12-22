using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// El cuerpo entero de la maestra que se ve en el espejo: camina y voltea con ella, con su ropa o con el traje de baño del color que
    /// haya escogido. Es un personaje ficticio. No es testigo de nada.
    /// </summary>
    public class CuerpoMaestra : Personaje
    {
        public static CuerpoMaestra Con(bool traje) => traje ? enTraje : enRopa;
        static CuerpoMaestra enTraje, enRopa;

        public bool traje;
        CharacterController cc;
        Renderer[] dibujos;
        MaterialPropertyBlock color;

        protected override string Nombre => "Maestra";
        protected override string SituacionPedo => null;
        protected override bool Sentada => Sentarse.I != null && Sentarse.I.Sentada;

        protected override void Awake()
        {
            base.Awake();
            if (traje) enTraje = this; else enRopa = this;
            testigo.enabled = false;
            cc = GetComponentInParent<CharacterController>();
            dibujos = GetComponentsInChildren<Renderer>(true);
        }

        protected override void Start() => Mostrar(!traje);      // sin jugador: no se sigue a sí misma con la mirada

        protected override void Update()
        {
            var v = cc.velocity;
            caminando = !Sentada && new Vector2(v.x, v.z).magnitude > 0.3f;
        }

        void Mostrar(bool si) { foreach (var r in dibujos) r.enabled = si; }

        /// Cambia lo que trae puesto. tela = color del traje.
        public static void Vestir(bool conTraje, Color tela)
        {
            if (enRopa != null) enRopa.Mostrar(!conTraje);
            if (enTraje == null) return;
            enTraje.Mostrar(conTraje);
            if (!conTraje) return;
            enTraje.color ??= new MaterialPropertyBlock();
            enTraje.color.SetColor("_BaseColor", tela);
            foreach (var r in enTraje.dibujos) if (r.sharedMaterial != null && r.sharedMaterial.name.EndsWith(".traje")) r.SetPropertyBlock(enTraje.color);
        }
    }
}
