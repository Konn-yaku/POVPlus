using System.Numerics;
using PovPlus;

internal static partial class Program
{
    private static void TestThirdPersonFraming()
    {
        // Use a one-unit projected width so the measured displacement is a
        // fraction of the screen and independent of the test lens.
        static float Read(ThirdPersonFraming rig, float yaw) =>
            Vector3.Dot(rig.Offset(1, yaw, 2, 2 * MathF.Atan(0.25f), 1),
                new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw)));

        static (float peak, float after, float reverse, float jump) Run(int fps, float sign,
            float amount = 5, float recovery = 0.7f)
        {
            var rig = new ThirdPersonFraming();
            var pos = Vector3.Zero;
            float yaw = 0, peak = 0, after = 0, reverse = 0, jump = 0, previous = 0;
            for (int i = 0; i < 6 * fps; i++)
            {
                // Follow the reference clip's S turn. Yaw follows the actor,
                // so a side-velocity-only solution would show almost no motion.
                var t = i / (float)fps;
                var rate = t is >= 1 and < 2 ? 2.8f : t is >= 3 and < 4 ? -2.8f : 0;
                yaw = FirstPersonMath.Wrap(yaw - sign * rate / fps);
                pos += new Vector3(-MathF.Sin(yaw), 0, -MathF.Cos(yaw)) * (6f / fps);
                rig.Update(1, pos, false, yaw, 1f / fps, false, amount, recovery);
                var offset = Read(rig, yaw);
                Check(float.IsFinite(offset) && Math.Abs(offset) <= amount * .01f + 1e-5f, "Bounded third-person framing");
                if (i == 2 * fps - 1) peak = offset;
                if (i == (int)(2.5f * fps) - 1) after = offset;
                if (i == 4 * fps - 1) reverse = offset;
                jump = Math.Max(jump, Math.Abs(offset - previous));
                previous = offset;
            }
            Check(Math.Abs(previous) < 0.001f, "Straight travel recenters after a bend");
            return (peak, after, reverse, jump);
        }

        var reference = Run(60, 1);
        foreach (var fps in new[] { 30, 60, 144, 240 })
        {
            var a = Run(fps, 1);
            var b = Run(fps, -1);
            Check(a.peak > .043f && a.reverse < -.043f && a.after > 0 && a.after < .02f, "Lead into either bend and settle gradually");
            Check(Near(a.peak, -b.peak) && Near(a.reverse, -b.reverse), "Left and right turns mirror");
            Check(Math.Abs(a.after - reference.after) < .002f && a.jump * fps < .36f, "Pan remains smooth across frame rates");
            var steady = new ThirdPersonFraming();
            var position = new Vector3(700, 100, -700);
            for (int i = 0; i < 4 * fps; i++)
            {
                var moving = i < 2 * fps;
                if (moving && i % 2 == 0) position.Z -= (i < fps ? 12f : 16f) / fps;
                position.Y += MathF.Sin(i) * 0.05f;
                var yaw = moving ? 0 : 0.04f * i;
                steady.Update(1, position, false, yaw, 1f / fps, false, 5, .7f);
                Check(Read(steady, yaw) == 0, "Straight sprint, steps, repeated samples and idle orbit do not pan");
            }
        }
        Check(Run(60, 1, 0).peak == 0 && Near(Run(60, 1, 2.5f).peak, reference.peak * .5f), "Adjustable shift");
        Check(Run(60, 1, 5, .25f).after < Run(60, 1, 5, 1.1f).after, "Adjustable recenter time");
        var pan = new ThirdPersonFraming();
        var p = Vector3.Zero;
        void Travel(int frames, bool free = false, bool ride = false)
        {
            for (int i = 0; i < frames; ++i)
                pan.Update(1, p += new Vector3(.1f, 0, 0), ride, 0, 1f / 60, free, 5, .7f);
        }
        Travel(120);
        Check(Read(pan, 0) is > .014f and < .016f, "Strafing leads less than turning");
        var near = pan.Offset(1, 0, 3, .75f, 2);
        var far = pan.Offset(1, 0, 6, .75f, 2);
        Check(near.Y == 0 && near.Z == 0 && Near(near.X * 2, far.X), "Only translate horizontally, compensating zoom");
        Check(pan.Offset(2, 0, 3, .75f, 2) == default && pan.Offset(1, 0, .1f, .75f, 2) == default, "Filter other actors and very close zoom");
        Travel(120, true);
        Check(Read(pan, 0) == 0, "Free look releases lateral motion");
        Travel(90);
        Travel(1, ride: true);
        Check(Read(pan, 0) == 0, "Mount changes start at center");
        Travel(100, ride: true);
        pan.Update(1, p += Vector3.UnitX * 300, true, 0, 1f / 60, false, 5, .7f);
        Check(Read(pan, 0) == 0, "Teleport clears lead");
        Travel(90);
        for (int i = 0; i < 150; i++) pan.Update(1, p, false, 0, 1f/60, false, 5, .7f);
        Check(Read(pan, 0) == 0, "Stopping returns fully to center");
        Travel(60);
        pan.Reset();
        Check(Read(pan, 0) == 0, "Camera switch or GPose releases framing");
    }
}
