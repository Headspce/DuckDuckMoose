using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && DDM_HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DuckDuckMoose
{
    /// <summary>
    /// What the player is asking for right now, for whichever of the duck and the moose is being steered.
    /// </summary>
    public struct PlayerControls
    {
        public Vector2 Direction;
        /// <summary>The main button went down: the duck hops, the moose headbutts.</summary>
        public bool Act;
        /// <summary>The main button is held: the duck glides.</summary>
        public bool ActHeld;
        /// <summary>The duck turns edge-on for as long as this is held.</summary>
        public bool Sideways;
        /// <summary>One tap picks up one thing at a hotspot.</summary>
        public bool Collect;
        public bool Swap;
        public bool Leave;
        /// <summary>Turning the camera in an open level, in degrees this frame: x around, y up.</summary>
        public Vector2 Look;

        const float TurnSpeed = 110f;

        /// <summary>
        /// Arrows, WASD or stick. Space or the bottom gamepad button to act, Shift or the left button to
        /// turn sideways, E or the right shoulder to collect, Tab, Q or the top button to swap, and Escape or the right button to leave.
        /// </summary>
        public static PlayerControls Read()
        {
            var c = new PlayerControls { Direction = DuckInput.Direction() };
#if ENABLE_LEGACY_INPUT_MANAGER
            c.Act = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
            c.ActHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0);
            c.Sideways = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.JoystickButton2);
            c.Collect = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton5);
            c.Swap = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton3);
            c.Leave = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            if (Input.GetKey(KeyCode.C)) c.Look.x += TurnSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.Z)) c.Look.x -= TurnSpeed * Time.deltaTime;
            if (Input.GetMouseButton(1)) c.Look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 4f;
#elif ENABLE_INPUT_SYSTEM && DDM_HAS_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                c.Act = k.spaceKey.wasPressedThisFrame;
                c.ActHeld = k.spaceKey.isPressed;
                c.Sideways = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                c.Collect = k.eKey.wasPressedThisFrame;
                c.Swap = k.tabKey.wasPressedThisFrame || k.qKey.wasPressedThisFrame;
                c.Leave = k.escapeKey.wasPressedThisFrame;
                if (k.cKey.isPressed) c.Look.x += TurnSpeed * Time.deltaTime;
                if (k.zKey.isPressed) c.Look.x -= TurnSpeed * Time.deltaTime;
            }
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) c.Look += Mouse.current.delta.ReadValue() * 0.2f;
            Gamepad g = Gamepad.current;
            if (g != null)
            {
                c.Act |= g.buttonSouth.wasPressedThisFrame;
                c.ActHeld |= g.buttonSouth.isPressed;
                c.Sideways |= g.buttonWest.isPressed;
                c.Collect |= g.rightShoulder.wasPressedThisFrame;
                c.Swap |= g.buttonNorth.wasPressedThisFrame;
                c.Leave |= g.buttonEast.wasPressedThisFrame;
                c.Look += g.rightStick.ReadValue() * (TurnSpeed * Time.deltaTime);
            }
#endif
            TouchPad.Read(ref c);
            AutoPlay.Take(ref c);
            return c;
        }
    }
}
