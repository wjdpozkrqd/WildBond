using UnityEngine;

namespace WildBond.Core
{
    /// <summary>Shared state written by the on-screen touch controls, read by the player and camera.</summary>
    public static class VirtualInput
    {
        /// <summary>Joystick output, x = strafe, y = forward, magnitude 0..1.</summary>
        public static Vector2 Move;

        /// <summary>Set by the jump button; the player controller consumes it each frame.</summary>
        public static bool JumpQueued;
    }
}
