using UnityEngine;

namespace Nbp
{
    /// Las poses en el agua, sobre el mismo esqueleto que las de caminar.
    public abstract partial class Personaje
    {
        /// Cómo va en el agua; Ninguno = camina o está parada como siempre.
        protected virtual Estilo Nada => Estilo.Ninguno;
        /// De 0 a 1: la cara hacia el agua, al hacer burbujas.
        protected virtual float Hunde => 0f;
        /// Más rápido o más lento que los demás.
        protected virtual float Compas => 1f;

        protected float brazos, patada;
        PoseAgua vista;
        Estilo antesNada;
        protected Transform ManoIzq => manoIzq != null ? manoIzq : manoIzq = Buscar("hand_l");
        protected Transform ManoDer => manoDer;
        protected Transform Cabeza => cabeza;
        Transform manoIzq;

        /// Del piso a la cadera, en el mundo.
        protected float AltoDeCadera => caderaReposo.y * transform.localScale.y;

        /// Deja la cadera en ese punto con el cuerpo acostado: inclina positivo = boca abajo, con la cabeza hacia donde va.
        protected void PonerEnAgua(Vector3 donde, float rumbo, float inclina)
        {
            var giro = Quaternion.Euler(0f, rumbo + 180f, 0f) * Quaternion.Euler(-inclina, 0f, 0f);      // el modelo ve hacia su -z
            transform.SetPositionAndRotation(donde - giro * Vector3.Scale(caderaReposo, transform.localScale), giro);
        }

        void PintarNado(Estilo e, float dt)
        {
            var (rb, rk) = Brazada.Ritmo(e);
            brazos += rb * Compas * dt;
            patada += rk * Compas * dt;
            var p = Brazada.Pose(e, brazos, patada, Hunde);
            if (antesNada == Estilo.Ninguno) vista = p;
            antesNada = e;
            float k = 1f - Mathf.Exp(-dt * 14f);
            vista = Mezclar(vista, p, k);
            foreach (var (malla, i) in caras) malla.SetBlendShapeWeight(i, 0f);

            Vector3 x = Vector3.right, y = Vector3.up, z = Vector3.forward;
            float izq = Mathf.Sign(transform.InverseTransformPoint(brazoIzq.position).x), der = -izq;
            float ladoIzq = Mathf.Sign(transform.InverseTransformPoint(musloIzq.position).x);
            cadera.position = transform.TransformPoint(caderaReposo);
            float rueda = -der * vista.rueda;
            Poner(columna, Quaternion.AngleAxis(rueda, y));
            Poner(cabeza, Quaternion.AngleAxis(-rueda * 0.85f - der * vista.voltea, y) * Quaternion.AngleAxis(vista.nuca, x), columna);
            Poner(brazoIzq, Quaternion.AngleAxis(izq * vista.brazoIzqZ, z) * Quaternion.AngleAxis(vista.brazoIzqX, x) * bajarBrazoIzq, columna);
            Poner(brazoDer, Quaternion.AngleAxis(der * vista.brazoDerZ, z) * Quaternion.AngleAxis(vista.brazoDerX, x) * bajarBrazoDer, columna);
            Codo(antebrazoIzq, bajarBrazoIzq, rectoIzq, Quaternion.AngleAxis(vista.codoIzq, x), brazoIzq);
            Codo(antebrazoDer, bajarBrazoDer, rectoDer, Quaternion.AngleAxis(vista.codoDer, x), brazoDer);
            Pata(musloIzq, pantorrillaIzq, pieIzq, juntaIzq, puntaIzq, vista.musloIzq, vista.rodillaIzq, ladoIzq);
            Pata(musloDer, pantorrillaDer, pieDer, juntaDer, puntaDer, vista.musloDer, vista.rodillaDer, -ladoIzq);

            void Pata(Transform muslo, Transform pantorrilla, Transform pie, Quaternion junta, Quaternion punta, float m, float r, float lado)
            {
                r = Mathf.Max(0f, r - rodillaDeFabrica);
                var abre = Quaternion.AngleAxis(lado * vista.abre, z);
                Poner(muslo, abre * Quaternion.AngleAxis(m, x) * junta);
                Poner(pantorrilla, Quaternion.AngleAxis(-r, x), muslo);
                Poner(pie, abre * Quaternion.AngleAxis(m - r + vista.punta, x) * punta);
            }
        }

        static PoseAgua Mezclar(PoseAgua a, PoseAgua b, float k) => new()
        {
            // los brazos dan la vuelta completa: se mezclan por el lado corto
            brazoIzqX = Mathf.LerpAngle(a.brazoIzqX, b.brazoIzqX, k), brazoDerX = Mathf.LerpAngle(a.brazoDerX, b.brazoDerX, k),
            brazoIzqZ = Mathf.Lerp(a.brazoIzqZ, b.brazoIzqZ, k), brazoDerZ = Mathf.Lerp(a.brazoDerZ, b.brazoDerZ, k), codoIzq = Mathf.Lerp(a.codoIzq, b.codoIzq, k), codoDer = Mathf.Lerp(a.codoDer, b.codoDer, k),
            musloIzq = Mathf.Lerp(a.musloIzq, b.musloIzq, k), musloDer = Mathf.Lerp(a.musloDer, b.musloDer, k), abre = Mathf.Lerp(a.abre, b.abre, k), rodillaIzq = Mathf.Lerp(a.rodillaIzq, b.rodillaIzq, k),
            rodillaDer = Mathf.Lerp(a.rodillaDer, b.rodillaDer, k), punta = Mathf.Lerp(a.punta, b.punta, k), nuca = Mathf.Lerp(a.nuca, b.nuca, k), voltea = Mathf.Lerp(a.voltea, b.voltea, k), rueda = Mathf.Lerp(a.rueda, b.rueda, k),
        };

        /// Para las imágenes de prueba en el editor.
        public void PosarNado(Estilo e, float enBrazos, float enPatada, float hunde = 0f)
        {
            if (reposo.Count == 0) Preparar();
            foreach (var m in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { m.updateWhenOffscreen = true; m.forceMatrixRecalculationPerRender = true; }
            brazos = enBrazos; patada = enPatada;
            antesNada = Estilo.Ninguno;
            vista = Brazada.Pose(e, enBrazos, enPatada, hunde);
            antesNada = e;
            PintarNado(e, 0f);
        }
    }
}
