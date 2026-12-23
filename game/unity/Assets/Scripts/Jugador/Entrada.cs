using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Nbp
{
    /// <summary>
    /// Controles a dos pulgares: el lado izquierdo es un joystick que aparece donde pones el dedo;
    /// el lado derecho se arrastra para mirar. En el editor también sirve teclado (WASD) y mouse (clic derecho).
    /// </summary>
    public class Entrada : MonoBehaviour
    {
        public static Entrada I { get; private set; }

        /// Caminar: x = lateral, y = adelante (-1..1).
        public Vector2 Mover { get; private set; }
        /// Giro de la vista en grados en este cuadro: x = horizontal, y = vertical.
        public Vector2 Mirar { get; private set; }
        public bool JoystickActivo { get; private set; }
        public Vector2 JoystickOrigen { get; private set; }
        public Vector2 JoystickPunta { get; private set; }
        /// El dedo se salió por mucho del joystick hacia adelante, o la tecla de mayúsculas: quiere correr.
        public bool Empuja { get; private set; }
        public float RadioJoystick => Screen.height * 0.12f;

        [Tooltip("Grados por píxel, normalizado a una pantalla de 1080 de alto")]
        public float sensibilidad = 0.13f;
        /// La interfaz dice si un punto de la pantalla cae sobre un botón (para no confundirlo con mirar).
        public Func<Vector2, bool> SobreBoton;

        int dedoJoystick = -1;
        int dedoVista = -1;

        void OnEnable()
        {
            I = this;
            EnhancedTouchSupport.Enable();
        }

        void OnDisable() => EnhancedTouchSupport.Disable();

        void Update()
        {
            var mover = Vector2.zero;
            var mirar = Vector2.zero;
            float escala = 1080f / Mathf.Max(1, Screen.height);
            bool joystickVivo = false, vistaViva = false, empuja = false;

            foreach (var t in Touch.activeTouches)
            {
                int id = t.touchId;
                if (t.phase == TouchPhase.Began && id != dedoJoystick && id != dedoVista)
                {
                    if (SobreBoton != null && SobreBoton(t.screenPosition)) continue;
                    if (t.screenPosition.x < Screen.width * 0.42f && dedoJoystick < 0)
                    {
                        dedoJoystick = id;
                        JoystickOrigen = t.screenPosition;
                    }
                    else if (dedoVista < 0) dedoVista = id;
                }
                bool termino = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                if (id == dedoJoystick)
                {
                    joystickVivo = !termino;
                    var d = Vector2.ClampMagnitude(t.screenPosition - JoystickOrigen, RadioJoystick);
                    JoystickPunta = JoystickOrigen + d;
                    if (!termino) mover = d / RadioJoystick;
                    empuja = !termino && t.screenPosition.y - JoystickOrigen.y > RadioJoystick * (Empuja ? 1.25f : 1.7f);
                }
                else if (id == dedoVista)
                {
                    vistaViva = !termino;
                    if (!termino) mirar += t.delta * sensibilidad * escala;
                }
            }
            if (!joystickVivo) dedoJoystick = -1;
            if (!vistaViva) dedoVista = -1;
            JoystickActivo = joystickVivo;

            // teclado y mouse (editor o teléfono con teclado)
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                empuja |= kb.leftShiftKey.isPressed;
                if (x != 0 || y != 0) mover = Vector2.ClampMagnitude(mover + new Vector2(x, y), 1f);
                mirar.x += ((kb.rightArrowKey.isPressed ? 1 : 0) - (kb.leftArrowKey.isPressed ? 1 : 0)) * 110f * Time.deltaTime;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed) mirar += mouse.delta.ReadValue() * 0.15f;

            Empuja = empuja;
            Mover = mover;
            Mirar = mirar;
        }
    }
}
