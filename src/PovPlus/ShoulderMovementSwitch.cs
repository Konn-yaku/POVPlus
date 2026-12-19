using System;
using System.Numerics;

namespace PovPlus;

// Use actual travel so keyboard, gamepad, autorun and flying work alike.
// Issue one request per change of motion. A blocked request can be retried
// while the player is still doing the same thing.
internal struct ShoulderMovementSwitch
{
    private const float StartSeconds = 0.08f, StopSeconds = 0.45f;
    private nint actor;
    private Vector3 previous;
    private bool riding, moving;
    private float elapsed;
    private bool pending;

    internal void ManualOverride()
    {
        pending = false;
        // Also consume a start/stop that was already being confirmed when
        // the player switched, so it cannot undo their choice a few frames later.
        if (elapsed > 0) moving = !moving;
        elapsed = 0;
    }

    internal void Complete() => pending = false;

    internal bool? Sample(nint player, Vector3 position, float dt, bool mounted,
        bool resumeShoulder, bool manual)
    {
        if (player == 0 || !float.IsFinite(position.LengthSquared()) ||
            !float.IsFinite(dt) || dt < 0 || dt > 0.25f)
        {
            this = default;
            return null;
        }
        if (dt == 0) return null;
        var travel = position - previous;
        previous = position;
        if (!mounted) travel.Y = 0;
        var distance = travel.Length();
        if (actor != player || riding != mounted || distance > Math.Max(3, 40 * dt))
        {
            actor = player;
            riding = mounted;
            moving = resumeShoulder;
            elapsed = 0;
            pending = false;
            return null;
        }

        var travelling = distance > dt * (moving ? 0.12f : 0.30f);
        if (travelling == moving) elapsed = 0;
        else elapsed += dt;
        if (manual)
        {
            ManualOverride();
            return null;
        }
        if (elapsed >= (moving ? StopSeconds : StartSeconds))
        {
            moving = travelling;
            elapsed = 0;
            pending = true;
        }
        return pending && moving == travelling ? moving : null;
    }
}
