using System;

namespace PovPlus;

[Serializable]
public sealed class ShoulderCombatSettings
{
    internal const float MaxSide = 2, MaxHeight = 1.5f, MaxSeconds = 3;
    internal const float DefaultHeight = 0.15f, DefaultEnter = 0.35f, DefaultExit = 0.8f;
    public bool Enabled;
    public float Side, Height = DefaultHeight;
    // Legacy additive distance, retained so existing configurations and presets still load.
    public float Distance = 1;
    public float EnterSeconds = DefaultEnter, ExitSeconds = DefaultExit;

    internal readonly record struct CombatFraming(float Side, float Height, float Weight);

    // The phase belongs to the active shoulder camera, never to saved settings.
    internal CombatFraming Advance(ref float phase, bool inCombat, float dt, bool riding)
    {
        if (riding)
        {
            phase = 0;
            return default;
        }
        var entering = Enabled && inCombat;
        var seconds = entering ? ShoulderRig.Bound(EnterSeconds, 0, MaxSeconds, DefaultEnter)
                               : ShoulderRig.Bound(ExitSeconds, 0, MaxSeconds, DefaultExit);
        if (seconds == 0) phase = entering ? 1 : 0;
        else phase = Math.Clamp(phase + (entering ? dt : -dt) / seconds, 0, 1);
        var weight = phase * phase * (3 - 2 * phase);
        return new CombatFraming(
            weight * ShoulderRig.Bound(Side, -MaxSide, MaxSide, 0),
            weight * ShoulderRig.Bound(Height, -MaxHeight, MaxHeight, DefaultHeight),
            weight);
    }
}
