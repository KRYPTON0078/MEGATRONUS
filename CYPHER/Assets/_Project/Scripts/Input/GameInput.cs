using UnityEngine;

namespace Cypher.InputSys
{
    /// <summary>
    /// Keyboard + wired gamepad (classic Input Manager). Xbox-style layout:
    /// left stick move, A jump, B dodge, X punch, Y kick, LB block, RB heavy,
    /// Back finisher, Start hub, R3 lock-on, LT walk, RT sprint, A/Submit interact.
    /// </summary>
    public static class GameInput
    {
        const float StickDead = 0.2f;
        static bool sprintAxisOk = true;
        static bool walkAxisOk = true;

        static float SoftAxis(string name, ref bool ok)
        {
            if (!ok) return 0f;
            try { return UnityEngine.Input.GetAxisRaw(name); }
            catch (System.ArgumentException) { ok = false; return 0f; }
        }

        public static Vector2 Move
        {
            get
            {
                float h = UnityEngine.Input.GetAxisRaw("Horizontal");
                float v = UnityEngine.Input.GetAxisRaw("Vertical");
                var m = new Vector2(h, v);
                if (m.magnitude < StickDead) return Vector2.zero;
                if (m.sqrMagnitude > 1f) m.Normalize();
                return m;
            }
        }

        public static bool JumpDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.LeftAlt)
            || UnityEngine.Input.GetButtonDown("Jump")
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton0);

        public static bool SprintHeld =>
            UnityEngine.Input.GetKey(KeyCode.LeftShift)
            || UnityEngine.Input.GetKey(KeyCode.RightShift)
            || SoftAxis("Sprint", ref sprintAxisOk) > 0.45f
            || UnityEngine.Input.GetKey(KeyCode.JoystickButton8);

        public static bool WalkHeld =>
            UnityEngine.Input.GetKey(KeyCode.LeftControl)
            || SoftAxis("Walk", ref walkAxisOk) > 0.45f;

        public static bool PunchDown =>
            UnityEngine.Input.GetMouseButtonDown(0)
            || UnityEngine.Input.GetKeyDown(KeyCode.J)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton2)
            || UnityEngine.Input.GetButtonDown("Fire1");

        public static bool KickDown =>
            UnityEngine.Input.GetMouseButtonDown(1)
            || UnityEngine.Input.GetKeyDown(KeyCode.K)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton3)
            || UnityEngine.Input.GetButtonDown("Fire2");

        public static bool HeavyDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.L)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton5);

        public static bool FinisherDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.F)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton6);

        public static bool DodgeDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.Space)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton1);

        public static bool BlockHeld =>
            UnityEngine.Input.GetKey(KeyCode.Q)
            || UnityEngine.Input.GetKey(KeyCode.JoystickButton4);

        public static bool LockOnDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.Tab)
            || UnityEngine.Input.GetMouseButtonDown(2)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton9);

        public static bool InteractDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.E)
            || UnityEngine.Input.GetButtonDown("Submit");

        public static bool TravelDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.T);

        public static bool MapDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.M);

        /// <summary>GTA-style weapon wheel (G / D-pad left equivalent).</summary>
        public static bool WeaponWheelDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.G)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton11);

        public static bool WeaponWheelHeld =>
            UnityEngine.Input.GetKey(KeyCode.G);

        public static bool HubDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.H)
            || UnityEngine.Input.GetKeyDown(KeyCode.JoystickButton7);

        public static bool CancelDown =>
            UnityEngine.Input.GetKeyDown(KeyCode.Escape)
            || UnityEngine.Input.GetButtonDown("Cancel");
    }
}
