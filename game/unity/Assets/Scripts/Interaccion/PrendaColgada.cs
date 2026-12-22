using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>
    /// Traje de baño en su gancho, toalla en el toallero o el suéter que un maestro olvidó en su silla. Al tomarla se vuelve una <see cref="Prenda"/> suelta que se puede llevar a
    /// cualquier lado; el gancho queda vacío hasta que la cuelguen o la intendenta la lave.
    /// </summary>
    public class PrendaColgada : Interactuable
    {
        static readonly HashSet<string> fuera = new();
        static readonly List<PrendaColgada> todas = new();

        public TipoPrenda tipo;
        public MaterialesPapel materiales;
        [Tooltip("Cómo se ve suelta (la toalla se arruga). Vacío = la misma forma")]
        public Mesh mallaSuelta;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Olvidar() { fuera.Clear(); todas.Clear(); }

        void OnEnable() => todas.Add(this);
        void OnDisable() => todas.Remove(this);
        void Start() => Mostrar(!fuera.Contains(name));

        void Mostrar(bool si)
        {
            GetComponent<Renderer>().enabled = si;
            GetComponent<Collider>().enabled = si;
        }

        public override string Accion => tipo switch { TipoPrenda.Traje => "Tomar el traje de baño", TipoPrenda.Sueter => "Tomar el suéter olvidado", _ => "Tomar la toalla" };
        public override Gesto Gesto => Gesto.Tomar;

        public override void Usar(Manos manos)
        {
            fuera.Add(name);
            Mostrar(false);
            var p = Prenda.Crear(new DatosPrenda
            {
                tipo = tipo, id = name, casa = transform.position, materiales = materiales,
                malla = mallaSuelta != null ? mallaSuelta : GetComponent<MeshFilter>().sharedMesh,
                telas = mallaSuelta != null ? new[] { GetComponent<Renderer>().sharedMaterials[0] } : GetComponent<Renderer>().sharedMaterials,
            }, manos.PuntoCarga);
            manos.Tomar(p.Agarrable);
        }

        /// Vuelve a su lugar, limpia.
        public static void Devolver(string id)
        {
            fuera.Remove(id);
            foreach (var p in todas) if (p.name == id) p.Mostrar(true);
        }
    }
}
