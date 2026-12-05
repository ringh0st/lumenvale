using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Lumenvale
{
    /// <summary>
    /// One place that answers "what is the player asking for?".
    /// Touch buttons write into it; on a Mac you can also use the keyboard:
    /// WASD / arrows = walk, Shift = run, E or Space = use, R = restart.
    /// </summary>
    public static class GameInput
    {
        public static Vector2 Stick;   // set by the on-screen joystick
        public static bool RunHeld;    // set by the boot button
        static bool useQueued;         // set by the hand button

        public static void Reset()
        {
            Stick = Vector2.zero;
            RunHeld = false;
            useQueued = false;
        }

        public static void QueueUse() { useQueued = true; }

        public static Vector2 Move
        {
            get { return Vector2.ClampMagnitude(Stick + KeyboardMove(), 1f); }
        }

        public static bool Run
        {
            get { return RunHeld || KeyboardRun(); }
        }

        /// <summary>True once for every press of "use".</summary>
        public static bool ConsumeUse()
        {
            bool pressed = useQueued || KeyboardUse();
            useQueued = false;
            return pressed;
        }

#if ENABLE_INPUT_SYSTEM
        static Vector2 KeyboardMove()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = 0f, y = 0f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) y -= 1f;
            if (k.wKey.isPressed || k.upArrowKey.isPressed) y += 1f;
            return new Vector2(x, y);
        }

        static bool KeyboardRun()
        {
            Keyboard k = Keyboard.current;
            return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
        }

        static bool KeyboardUse()
        {
            Keyboard k = Keyboard.current;
            return k != null && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame);
        }

        public static bool RestartPressed()
        {
            Keyboard k = Keyboard.current;
            return k != null && k.rKey.wasPressedThisFrame;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        static Vector2 KeyboardMove()
        {
            float x = 0f, y = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
            return new Vector2(x, y);
        }

        static bool KeyboardRun() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }

        static bool KeyboardUse() { return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space); }

        public static bool RestartPressed() { return Input.GetKeyDown(KeyCode.R); }
#else
        static Vector2 KeyboardMove() { return Vector2.zero; }
        static bool KeyboardRun() { return false; }
        static bool KeyboardUse() { return false; }
        public static bool RestartPressed() { return false; }
#endif
    }
}
