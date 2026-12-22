using System.Collections.Generic;
using UnityEngine;

namespace Nbp
{
    /// <summary>Una bocina del pasillo: por aquí sale lo que se dice en el micrófono de dirección.</summary>
    public class Altavoz : MonoBehaviour
    {
        public static readonly List<AudioSource> Bocinas = new();
        AudioSource sonido;

        void Awake()
        {
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            sonido.spatialBlend = 0.8f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.minDistance = 5f;
            sonido.maxDistance = 60f;
        }

        void OnEnable() => Bocinas.Add(sonido);
        void OnDisable() => Bocinas.Remove(sonido);
    }
}
