using Akim.Core;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Akim.InputSys
{
    /// <summary>
    /// Tek giris noktasi. Oyun kodu klavye/dokunmatik ayrimini bilmez, sadece Move'u okur.
    /// Mobilde FloatingJoystick besler; editorde WASD/ok tuslari da calisir.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        Vector2 joystickValue;
        bool enabledInput = true;

        public Vector2 Move { get; private set; }
        public bool HasInput => Move.sqrMagnitude > 0.0001f;

        void Awake()
        {
            Services.Register(this);
        }

        void OnDestroy()
        {
            if (Services.Get<InputReader>() == this) Services.Unregister<InputReader>();
        }

        /// <summary>FloatingJoystick her karede bunu cagirir.</summary>
        public void SetJoystick(Vector2 value)
        {
            joystickValue = value;
        }

        /// <summary>Seviye atlama paneli acikken hareket kesilir.</summary>
        public void SetEnabled(bool value)
        {
            enabledInput = value;
            if (!value)
            {
                joystickValue = Vector2.zero;
                Move = Vector2.zero;
            }
        }

        void Update()
        {
            if (!enabledInput)
            {
                Move = Vector2.zero;
                return;
            }

            Vector2 v = joystickValue;

            if (v.sqrMagnitude < 0.0001f)
                v = ReadKeyboard();

            if (v.sqrMagnitude > 1f) v.Normalize();
            Move = v;
        }

        static Vector2 ReadKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;

            Vector2 v = Vector2.zero;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1f;
            return v;
#else
            return new Vector2(
                UnityEngine.Input.GetAxisRaw("Horizontal"),
                UnityEngine.Input.GetAxisRaw("Vertical"));
#endif
        }
    }
}
