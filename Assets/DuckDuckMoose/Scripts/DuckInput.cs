using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && DDM_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DuckDuckMoose
{
    /// <summary>
    /// Arrow keys, WASD or a gamepad stick to steer, and Enter, Space or the bottom gamepad button to choose.
    /// Works with either of Unity's input settings.
    /// </summary>
    public static class DuckInput
    {
        /// <summary>Any direction, with a length from 0 to 1.</summary>
        public static Vector2 Direction()
        {
            if (DuckDuckMoose.AutoPlay.On) return DuckDuckMoose.AutoPlay.Pressed.Direction;
            Vector2 d = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) d.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) d.x += 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) d.y -= 1f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) d.y += 1f;
            if (d == Vector2.zero) d = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.isPressed || k.aKey.isPressed) d.x -= 1f;
                if (k.rightArrowKey.isPressed || k.dKey.isPressed) d.x += 1f;
                if (k.downArrowKey.isPressed || k.sKey.isPressed) d.y -= 1f;
                if (k.upArrowKey.isPressed || k.wKey.isPressed) d.y += 1f;
            }
            if (d == Vector2.zero && Gamepad.current != null)
            {
                d = Gamepad.current.leftStick.ReadValue();
                if (d.magnitude < 0.3f) d = Gamepad.current.dpad.ReadValue();
            }
#endif
            return Vector2.ClampMagnitude(d, 1f);
        }

        public static bool Choose()
        {
            if (DuckDuckMoose.AutoPlay.On) return DuckDuckMoose.AutoPlay.Choose;
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
                || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) return true;
            return Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>Opens and closes the list of controls: H, the question mark key, or the top gamepad button.</summary>
        public static bool Help()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.JoystickButton3);
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null && (k.hKey.wasPressedThisFrame || k.slashKey.wasPressedThisFrame)) return true;
            return Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>P turns demo mode on and off.</summary>
        public static bool AutoPlay()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.P);
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>True when the mouse or a finger has just pressed the screen, and where, in pixels.</summary>
        public static bool Click(out Vector2 at)
        {
            at = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
            at = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            if (Pointer.current == null) return false;
            at = Pointer.current.position.ReadValue();
            return Pointer.current.press.wasPressedThisFrame;
#else
            return false;
#endif
        }

        /// <summary>F marks the current level as finished. Only in the editor and development builds.</summary>
        public static bool FinishForTesting()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return false;
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F);
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
            return false;
#endif
        }
    }
}
