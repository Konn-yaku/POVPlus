using System;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace PovPlus;

// Hold LMB to keep the original travel heading while looking around. Releasing
// LMB ends the temporary heading override but deliberately leaves the camera
// at the orientation reached by the player instead of recentering it.
internal struct ShoulderFreeLook
{
    private const int Left = (int)InputManager.MouseButtonHoldState.Left;
    private const int Right = (int)InputManager.MouseButtonHoldState.Right;

    private bool active;
    private float movementYaw;
    internal readonly bool Active => active;

    internal static bool LeftDrag(int buttons, bool dragging) =>
        dragging && buttons == Left;

    internal void UpdateInput(int buttons, bool dragging, float nativeYaw)
    {
        if ((buttons & Right) != 0)
        {
            this = default;
            return;
        }

        if (LeftDrag(buttons, dragging))
        {
            if (!Active)
            {
                if (!float.IsFinite(nativeYaw)) return;
                movementYaw = nativeYaw;
                active = true;
            }
        }
        else if ((buttons & Left) == 0) active = false;
    }

    internal readonly float MovementYaw(float nativeYaw) => active ? movementYaw : nativeYaw;

    internal readonly int RotationMode(int nativeMode) =>
        StationaryLook.CameraRotationMode(nativeMode, active);
}
