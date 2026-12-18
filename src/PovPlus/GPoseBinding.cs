namespace PovPlus;

// GPose animates a separate copy of the player. Never borrow slot 0's pose
// while the copy is loading, or bind the player's eyes to someone else's shot.
internal struct GPoseBinding
{
    internal const int Mode = 3;
    internal const int PlayerIndex = 201;
    internal nint Camera { get; private set; }
    internal nint Actor { get; private set; }
    private nint skeleton;
    private CameraValueOverride tilt;

    internal static bool IsSelf(nint player, nint copy, nint selected, nint pivot)
    {
        if (player == 0 || copy == 0 || player == copy) return false;
        // The camera can be using a proxy pivot. The GPose selection takes priority.
        var subject = selected != 0 ? selected : pivot;
        return subject == player || subject == copy;
    }

    internal bool Begin(nint camera, nint actor, nint poseSkeleton)
    {
        if (Camera == camera && Actor == actor && skeleton == poseSkeleton) return false;
        if (Camera != camera) tilt = default;
        Camera = camera;
        Actor = actor;
        skeleton = poseSkeleton;
        return true;
    }

    // Preserve the photographer's manual roll, including edits made while following.
    internal void ApplyTilt(ref float current, float offset) =>
        tilt.Apply(ref current, tilt.Underlying(current) + offset);

    internal void Release(ref float current)
    {
        tilt.Restore(ref current);
        this = default;
    }
}
