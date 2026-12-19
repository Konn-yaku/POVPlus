using System;
using System.Numerics;

namespace PovPlus;

// Screen-space lead for the ordinary third-person orbit. The travel path is
// sampled in world space so neither camera input nor our own pan steers it.
internal sealed class ThirdPersonFraming
{
    internal const float DefaultPercent = 5f, MaxPercent = 10f;
    internal const float DefaultReturn = 0.7f, MinReturn = 0.2f, MaxReturn = 1.6f;
    private nint actor;
    private bool mounted;
    private Vector2 previous, velocity;
    private float inner, lead, travelYaw;

    internal void Reset()
    {
        actor = 0;
        velocity = default;
        inner = lead = travelYaw = 0;
    }

    internal void Update(nint player, Vector3 position, bool riding, float yaw, float dt,
        bool freeLook, float percent, float returnSeconds)
    {
        if (player == 0 || !float.IsFinite(position.LengthSquared()) || !float.IsFinite(yaw) ||
            !float.IsFinite(dt) || dt < 0 || dt > 0.25f || percent <= 0)
        {
            Reset();
            return;
        }
        if (dt == 0) return;
        var point = new Vector2(position.X, position.Z);
        var delta = point - previous;
        previous = point;
        var limit = Math.Max(3, 40 * dt);
        if (player != actor || mounted != riding || delta.LengthSquared() > limit * limit)
        {
            Reset();
            actor = player;
            mounted = riding;
            return;
        }

        // Separate curvature from acceleration along the path. Speed changes,
        // vertical steps and alternating duplicate position samples don't bend it.
        var prior = velocity;
        velocity = Vector2.Lerp(prior, delta / dt, 1 - MathF.Exp(-dt / 0.085f));
        // Turning the camera just after letting go of movement must not turn
        // the last few decaying velocity samples into a new strafe.
        if (delta.LengthSquared() > 0.04f * dt * dt) travelYaw = yaw;
        var mean = (prior + velocity) * 0.5f;
        var speed = mean.Length();
        float target = 0;
        if (!freeLook && speed > 0.5f)
        {
            var right = new Vector2(MathF.Cos(travelYaw), -MathF.Sin(travelYaw));
            var heading = mean / speed;
            var acceleration = (velocity - prior) / dt;
            var normal = acceleration - heading * Vector2.Dot(acceleration, heading);
            var bend = Vector2.Dot(normal, right) / Math.Max(speed, 3f);
            bend *= CameraTravelSpeed.SmoothRamp(MathF.Abs(bend), 0.08f, 0.25f);
            var sideways = Vector2.Dot(heading, right);
            sideways *= CameraTravelSpeed.SmoothRamp(MathF.Abs(sideways), 0.05f, 0.22f);
            var pace = CameraTravelSpeed.SmoothRamp(speed, 0.5f, 4f);
            var amount = ShoulderRig.Bound(percent, 0, MaxPercent, DefaultPercent) / 100;
            target = Math.Clamp(0.42f * bend + 0.3f * sideways, -1f, 1f) * pace * amount;
        }

        // Exact two-stage response. Follow a new turn promptly, ease back
        // without overshoot, and reach 95% of the return in the selected time.
        var release = ShoulderRig.Bound(returnSeconds, MinReturn, MaxReturn, DefaultReturn);
        var returning = inner * target >= 0 && MathF.Abs(target) < MathF.Abs(inner);
        var step = 4.744f * dt / (returning ? release : 0.32f);
        var decay = MathF.Exp(-step);
        lead = target + (lead - target + step * (inner - target)) * decay;
        inner = target + (inner - target) * decay;
        if (target == 0 && MathF.Abs(lead) + MathF.Abs(inner) < 0.00002f) inner = lead = 0;
    }

    internal Vector3 Offset(nint player, float yaw, float distance, float fov, float aspect)
    {
        if (actor != player || lead == 0 || !float.IsFinite(yaw) || !float.IsFinite(distance) ||
            distance <= 0.3f || !float.IsFinite(fov) || !float.IsFinite(aspect)) return default;
        var width = 2 * distance * MathF.Tan(0.5f * Math.Clamp(fov, 0.1f, 2.8f)) * Math.Clamp(aspect, 0.5f, 4f);
        var pan = Math.Clamp(lead * width, -2f, 2f) * CameraTravelSpeed.SmoothRamp(distance, 0.3f, 1.2f);
        return new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)) * pan;
    }
}
