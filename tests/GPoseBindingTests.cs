using PovPlus;

internal static partial class Program
{
    private static void TestGPoseBinding()
    {
        const int player = 10, copy = 11, other = 12, proxy = 13;
        Check(GPoseBinding.IsSelf(player, copy, copy, copy), "GPose follows the selected photo copy");
        Check(GPoseBinding.IsSelf(player, copy, copy, proxy), "GPose selection takes priority over a proxy pivot");
        Check(GPoseBinding.IsSelf(player, copy, 0, player), "GPose can pivot on the source player");
        Check(GPoseBinding.IsSelf(player, copy, 0, copy), "GPose can pivot on the copy before selection");
        Check(!GPoseBinding.IsSelf(player, copy, other, player), "Selecting someone else releases the camera");
        Check(!GPoseBinding.IsSelf(player, copy, 0, other), "A foreign camera target stays native");
        Check(!GPoseBinding.IsSelf(player, copy, 0, 0), "No subject stays native");
        Check(!GPoseBinding.IsSelf(player, 0, player, player), "Wait for the GPose model to load");
        Check(!GPoseBinding.IsSelf(player, player, player, player), "Never use the world skeleton as a copy");

        var binding = new GPoseBinding();
        Check(binding.Begin(30, copy, 40), "First photo frame starts new head tracking");
        Check(!binding.Begin(30, copy, 40), "Normal photo frames continue head tracking");
        Check(binding.Begin(30, copy, 41), "Replacing a skeleton rebases the head");
        var tilt = 0.32f;
        for (var i = 0; i < 120; i++) binding.ApplyTilt(ref tilt, 0.15f);
        Check(Near(tilt, 0.47f), "Head roll is additive without accumulating");
        tilt = -0.11f;
        binding.ApplyTilt(ref tilt, 0.02f);
        Check(Near(tilt, -0.09f), "New native roll is used immediately");
        binding.Release(ref tilt);
        Check(Near(tilt, -0.11f) && binding.Actor == 0 && binding.Camera == 0, "Changing subjects restores the new roll and releases the body");
        Check(binding.Begin(30, copy, 41), "Reselecting the same actor starts fresh");
        binding.ApplyTilt(ref tilt, 0.03f);
        tilt = 0.8f;
        binding.Release(ref tilt);
        Check(Near(tilt, 0.8f), "An external roll change survives GPose exit");
    }
}
