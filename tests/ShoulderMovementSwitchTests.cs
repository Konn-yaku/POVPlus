using System.Numerics;
using PovPlus;

internal static partial class Program
{
    private static void TestMovementPerspective()
    {
        const PovPerspective shoulder = PovPerspective.Shoulder, third = PovPerspective.ThirdPerson;
        foreach (var fps in new[] { 20, 30, 60, 144, 240 })
        foreach (var include in new[] { false, true })
        {
            var cycle = new ShoulderCycle();
            var dt = 1f / fps;
            uint frame = 0;
            bool combatPause = false;
            var position = new Vector3(400, 50, -100);
            PovPerspective? Step(float speed, bool first = false, bool hold = false)
            {
                cycle.Configure(include, false, true);
                position.X += speed * dt;
                var target = cycle.MovementTarget(++frame, 1, position, dt, false, false, first, combatPause);
                if (!hold && target.HasValue) cycle.CompleteMovementSwitch(target.Value);
                return target;
            }
            int Run(float seconds, float speed, bool first = false)
            {
                var transitions = 0;
                for (var i = 0; i < MathF.Ceiling(seconds * fps); ++i)
                    if (Step(speed, first).HasValue) transitions++;
                return transitions;
            }
            Check(Run(1, 0) == 0 && !cycle.Active, "Idle login leaves the camera alone");
            Check(Step(3) == null && Run(0.5f, 0) == 0, "A single nudge is ignored");
            Check(Run(1, 2) == 1 && cycle.MovementAutomatic && cycle.Active, "Walking enters shoulder exactly once");
            Check(Run(0.3f, 0) + Run(0.5f, -6) == 0 && cycle.Active, "Brief pauses and reversing direction do not toggle");
            Check(Run(0.4f, 0) == 0 && cycle.Active && Run(0.15f, 0) == 1 && !cycle.Active,
                "Stop returns to third person after the settling period");
            Check(Run(1, 6, true) + Run(1, 0, true) == 0 && !cycle.Active, "First person ignores movement");
            Check(Run(1, 6) == 1 && cycle.AllowToggle(frame, true, include) && !cycle.Active, "Manual exit always works");
            Check(Run(0.5f, 6, true) == 0 && cycle.AllowToggle(frame, false, include), "Manual exit from first person");
            Check(Run(2, 6) == 0 && !cycle.Active, "Keep manually selected third person while moving");
            Check(Run(1, 0) == 0 && Run(0.4f, 6) == 1 && cycle.Active, "Next start resumes switching");
            cycle.SuspendMountDetection();
            position += new Vector3(500, 20, 500);
            Check(Run(0.4f, 6) == 0 && cycle.Active && Run(0.6f, 0) == 1,
                "Zone changes keep only an existing automatic shoulder selection");
            position.X += 200;
            Check(Step(0) == null && Run(1, 0) == 0, "Teleport is not walking");
            for (var i = 0; i < fps; ++i) Step(3, hold: true);
            Check(!cycle.Active && Step(3) == shoulder, "Wait for camera permission when starting");
            for (var i = 0; i < fps; ++i) Step(0, hold: true);
            Check(cycle.Active && Step(0) == third, "Wait for free look or permission when stopping");
            Run(0.2f, 6);
            cycle.Configure(include, false, false);
            Check(!cycle.Active && !cycle.MovementAutomatic, "Turning the option off releases a movement-owned view");

            Run(.5f, 0);
            for (var i = 0; i < fps; ++i) Step(6, hold: true);
            combatPause = true;
            Check(Run(1, 6) + Run(1, 0) + Run(1, -6) == 0 && !cycle.Active,
                "Combat discards a pending start and ignores repeated movement");
            combatPause = false;
            Check(Step(-6) == null && Run(.3f, -6) == 1 && cycle.MovementAutomatic,
                "Leaving combat requires fresh travel before resuming shoulder view");
            combatPause = true;
            Check(Step(-6, hold: true) == third && cycle.Active && Step(-6) == third && !cycle.Active,
                "Combat returns only the movement-owned view and retries when the camera was busy");
            Check(Run(.6f, 6) + Run(1, 0) + Run(.6f, 6, first: true) == 0 && !cycle.Active,
                "No further switches in combat, including first person");
            combatPause = false;
            Check(Run(.6f, 0) == 0 && Run(.6f, 6) == 1 && Run(.6f, 0) == 1,
                "Standing still after combat leaves the original view until the next start");
            if (include)
            {
                Check(!cycle.AllowToggle(++frame, true) && cycle.Active, "Enter manual shoulder before combat");
                combatPause = true;
                Check(Run(.6f, 6) + Run(.6f, 0) == 0 && cycle.Active && !cycle.MovementAutomatic,
                    "Combat pause preserves a manually chosen shoulder view");
                Check(cycle.AllowToggle(++frame, true) && cycle.AllowToggle(++frame, false) &&
                    Run(.6f, 6) == 0 && !cycle.Active, "Manual cycling is still available in combat");
            }
        }

        var c = new ShoulderCycle();
        uint f = 0;
        var pos = Vector3.Zero;
        int Simulate(int frames, Vector3 velocity, bool riding = false, bool onMount = false)
        {
            int changes = 0;
            for (int i = 0; i < frames; ++i)
            {
                c.Configure(true, onMount, true);
                pos += velocity * 0.02f;
                var request = c.MovementTarget(++f, 2, pos, 0.02f, riding, onMount, false);
                if (!request.HasValue) continue;
                c.CompleteMovementSwitch(request.Value);
                changes++;
            }
            return changes;
        }

        Check(Simulate(50, Vector3.UnitY * 4) == 0 && Simulate(50, Vector3.UnitX * 0.05f) == 0,
            "A jump in place or minor position drift does not trigger");
        Check(Simulate(50, Vector3.UnitY * 4, true) == 1 && c.Active &&
            Simulate(50, Vector3.Zero, true) == 1 && !c.Active, "Vertical flight counts as movement without mount automation");
        Simulate(30, Vector3.Zero);
        Check(!c.AllowToggle(++f, true) && Simulate(50, Vector3.Zero) == 0 && c.Active,
            "Manual shoulder stays active at rest");
        for (int i = 0; i < 3; i++)
            Check(Simulate(30, Vector3.UnitZ) == 0 && Simulate(30, Vector3.Zero) == 0 &&
                c.Active && !c.MovementAutomatic, "Stopping must preserve manually selected shoulder view");
        c.SuspendMountDetection();
        Check(Simulate(30, Vector3.UnitY * 4, true) == 0 && Simulate(30, Vector3.Zero, true) == 0 &&
            c.Active && !c.MovementAutomatic, "Manual shoulder survives a zone change, flight and hovering");
        Check(c.AllowToggle(++f, true) && c.AllowToggle(++f, false) && !c.Active,
            "Manual cycling still leaves shoulder view");
        Simulate(30, Vector3.Zero);
        Check(Simulate(30, Vector3.UnitZ) == 1 && Simulate(30, Vector3.Zero) == 1 && !c.Active,
            "Switching back to third person restores automatic entry and exit");
        Simulate(30, Vector3.UnitZ);
        Check(c.MovementAutomatic && c.AllowToggle(++f, true) && c.AllowToggle(++f, false) &&
            !c.AllowToggle(++f, true) && !c.MovementAutomatic, "Selecting shoulder manually cancels a pending return");
        Check(Simulate(30, Vector3.UnitZ) == 0 && Simulate(30, Vector3.Zero) == 0 && c.Active,
            "Manual re-entry while moving survives the next stop");
        c.AllowToggle(++f, true);
        c.AllowToggle(++f, false);
        Simulate(2, Vector3.UnitZ * 5);
        c.AllowToggle(++f, false);
        Check(Simulate(50, Vector3.UnitZ * 5) == 0 && !c.Active, "Manual choice wins during the start delay");
        Simulate(25, Vector3.Zero);
        c.MountTarget(++f, false, third);
        Check(c.MountTarget(++f, true, third) == shoulder, "Mount takes precedence");
        c.CompleteMountSwitch(third);
        Check(c.MovementTarget(++f, 2, pos, .02f, true, true, false, pauseForCombat: true) == null && c.Automatic,
            "Pausing movement in combat leaves the mount's own return view intact");
        Check(Simulate(50, Vector3.UnitZ * 10, true, true) + Simulate(50, Vector3.Zero, true, true) == 0 &&
            c.MountTarget(++f, false, shoulder) == third, "Stopping on a mount preserves the original return view");
        c.CompleteMountSwitch(shoulder);
        Check(Simulate(50, Vector3.UnitX * 6, false, true) == 1 && c.Active, "Movement on foot resumes after dismount");
        Check(c.MountTarget(++f, true, shoulder) == null && Simulate(50, Vector3.Zero, true, true) == 0 && c.Active &&
            c.MountTarget(++f, false, shoulder) == null && Simulate(50, Vector3.Zero, false, true) == 1,
            "Mounting from movement-owned shoulder holds it until stopped on foot");
        c.Reset();
        Check(!c.Active && !c.MovementAutomatic && Simulate(50, Vector3.Zero) == 0, "Reset clears motion history");
    }
}
