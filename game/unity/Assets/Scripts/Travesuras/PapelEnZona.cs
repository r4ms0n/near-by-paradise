using UnityEngine;
using UnityEngine.SceneManagement;

namespace Nbp
{
    /// <summary>Cómo se ve el papel en cada estado.</summary>
    [System.Serializable]
    public class MaterialesPapel
    {
        public Material limpio, mojado, pipi, popo, manchaPipi, manchaPopo, trozo, charquito, telaPipi, telaPopo, rojo, manchaRojo, salpicaPipi, salpicaPopo;

        /// Mancha transparente para ropa y toallas.
        public Material Tela(EstadoPapel e) => e == EstadoPapel.Popo ? telaPopo : telaPipi;

        public Material Mancha(EstadoPapel e) => e switch { EstadoPapel.Popo => manchaPopo, EstadoPapel.Rojo => manchaRojo, _ => manchaPipi };

        public Material Elegir(EstadoPapel e, bool estaMojado) => e switch
        {
            EstadoPapel.Pipi => pipi,
            EstadoPapel.Popo => popo,
            EstadoPapel.Rojo => rojo,
            _ => estaMojado ? mojado : limpio,
        };
    }

    /// <summary>Uno por zona con baño: trae los materiales del papel y, al cargarse, aplica la limpieza que ya pasó.</summary>
    public class PapelEnZona : MonoBehaviour
    {
        public string zona;
        [Tooltip("La intendenta limpia aquí a sus horas (baños públicos). En la biblioteca no: ahí recoge la maestra")]
        public bool pasaLaIntendenta;
        public MaterialesPapel materiales;

        void Awake()
        {
            // antes de que arranquen los rollos, para que ya sepan cuánto papel les queda
            if (!pasaLaIntendenta) return;
            int n = MemoriaPapel.LimpiarLoViejo(zona, MemoriaPapel.Ahora);
            if (n > 0) Debug.Log($"[NBP] papel: la intendenta ya había recogido {n} en «{zona}»");
        }

        public static PapelEnZona De(Scene escena)
        {
            foreach (var p in FindObjectsByType<PapelEnZona>()) if (p.gameObject.scene == escena) return p;
            return null;
        }
    }
}
