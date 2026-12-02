using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Ryujinx.Input.HLE;
using Ryujinx.HLE.HOS.Services.Hid;

internal static unsafe class PoseChecks
{
    private static void Near(double actual, double expected)
    {
        if (!double.IsFinite(actual) || Math.Abs(actual - expected) > 0.00005)
            throw new Exception($"Expected {expected}, got {actual}");
    }

    // Optional comparison to the flat-pose Kalamar C implementation.
    [StructLayout(LayoutKind.Sequential)]
    private struct Config
    {
        internal double Gain, X, Y; internal int Invert; internal double Limit;
        internal int Upright, Body;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct Motion
    {
        internal long Dt, Number;
        internal fixed float Values[18];
        internal uint Attributes, Reserved;
    }
    [DllImport("kalamar-reference", CallingConvention = CallingConvention.Cdecl)]
    private static extern void mgyro_frame(void* state, Config* cfg, double dx, double dy, void* follow, double frame, double dt, Motion* sample);
    [DllImport("kalamar-reference", CallingConvention = CallingConvention.Cdecl)]
    private static extern void mgyro_reset(void* state, int upright);

    private static void CompareReference()
    {
        Config cfg = new() { Gain = .06, X = 1, Y = 1, Limit = 80 };
        double* referenceState = stackalloc double[16];
        mgyro_reset(referenceState, 0);
        MouseGyroPose pose = new();
        Random random = new(12);
        for (int i = 0; i < 1000; i++)
        {
            int x = random.Next(-500, 501), y = random.Next(-150, 151);
            double dt = 1d / (30 + i % 200);
            Motion motion = default;
            mgyro_frame(referenceState, &cfg, x, y, null, dt, dt, &motion);
            SixAxisInput s = pose.Sample(x, y, dt, cfg.Gain);
            for (int j = 0; j < 3; j++)
            {
                Near(s.Accelerometer[j], motion.Values[j]);
                Near(s.Gyroscope[j], motion.Values[3 + j]);
                Near(s.Rotation[j], motion.Values[6 + j]);
            }
            for (int j = 0; j < 9; j++) Near(s.Orientation[j], motion.Values[9 + j]);
        }
        Console.WriteLine("PASS: 1000 C-reference frames, 18 components per frame");
    }

    private static void Main(string[] args)
    {
        MouseGyroPose pose = new();
        var still = pose.Sample(0, 0, .01, .06);
        Near(still.Orientation[0], 1); Near(still.Orientation[4], 1); Near(still.Orientation[8], 1);
        Near(still.Accelerometer.Z, -1);
        var fast = pose.Sample(1500, 0, .01, .06);
        Near(fast.Rotation.Z, -.25); Near(fast.Gyroscope.Z, -25);
        pose.Reset();
        for (int i = 0; i < 10; i++) pose.Sample(150, 0, .02, .06);
        var idle = pose.Sample(0, 0, .02, .06);
        Near(idle.Rotation.Z, -.25); Near(idle.Gyroscope.Length(), 0);
        Near(pose.Sample(-1500, 0, .02, .06).Rotation.Length(), 0);
        pose.Sample(0, -5000, .02, .06);
        Near(pose.Sample(0, -30, .02, .06).Gyroscope.Length(), 0);
        var reverse = pose.Sample(0, 2, .02, .06);
        if (reverse.Gyroscope.X >= 0) throw new Exception("Pitch must reverse at once");
        Near(reverse.Accelerometer.Length(), 1);
        pose.Reset();
        Near(pose.Sample(0, 0, 0, .06).Rotation.Length(), 0);
        Console.WriteLine("PASS: neutral, rate, distance, stop, reversal, vertical limit, gravity, recenter");
        pose.Reset();
        var axes = pose.Sample(100, -100, .008, .06, .075, true);
        Near(axes.Rotation.X, 7.5 / 360);
        Near(axes.Gyroscope.Y, 0);
        Near(axes.Gyroscope.Z * Math.Cos(3.75 * Math.PI / 180), -6.0 / 360 / .008);
        Near(axes.Orientation[5], Math.Sin(7.5 * Math.PI / 180));
        var window = new YawRateWindow();
        double integral = 0;
        for (int i = 0; i < 48; i++)
            integral += .001 * window.Update(i % 8 == 0 && i < 32 ? .004 : 0, .001);
        Near(integral, .016);
        Near(window.Update(0, .001), 0);
        window.Reset();
        Near(window.Update(.008, .008), 1);
        Near(window.Update(-.008, .008), -1);
        Near(window.Update(0, .4), 0);
        Console.WriteLine("PASS: independent axis gains, tilt-compensated yaw, sparse reports, total turn, idle and reversal");
        foreach (double dt in new[] { .001, .004, .008, .016 })
        {
            pose.Reset();
            var plain = new MouseGyroPose();
            for (int i = 0; i < 240; i++)
            {
                int dy = i < 20 ? -2 : i < 40 ? 2 : 0;
                var led = pose.Sample(0, dy, dt, .06, .075, true, true);
                var raw = plain.Sample(0, dy, dt, .06, .075, true);
                double advance = (led.Rotation.X - raw.Rotation.X) * 360;
                if (Math.Abs(advance) > 1.50005 || (i == 12 && advance <= 0) || (i == 39 && advance >= 0))
                    throw new Exception("Invalid pitch anticipation");
                Near(led.Accelerometer.Length(), 1);
                if (i == 239) Near(advance, 0);
            }
            pose.Reset();
            var clamped = pose.Sample(0, -10000, dt, .06, .075, true, true);
            Near(clamped.Rotation.X, 80d / 360);
            if (pose.Sample(0, 1, dt, .06, .075, true, true).Rotation.X >= clamped.Rotation.X)
                throw new Exception("Pitch stuck at the limit on reversal");
            var released = pose.Sample(0, 9, .26, .06, .075, true, true);
            Near(released.Rotation.X, 79.25 / 360);
        }
        Console.WriteLine("PASS: transient pitch lead, bounded angle, reversal, settling and limits at four polling intervals");
        var assignments = MouseAimBindings.DefaultAssignments();
        if (new MouseAimBindings(assignments).Map(31) != (ControllerKeys.Zr | ControllerKeys.Zl))
            throw new Exception("Unexpected default mouse assignments");
        string[] actions = { "None", "R", "Y", "DpadRight", "RStick" };
        for (int i = 0; i < actions.Length; i++) assignments[i] = MouseAimBindings.Find(actions[i]);
        var mouse = new MouseAimBindings(assignments);
        if (mouse.Map(6) != (ControllerKeys.R | ControllerKeys.Y) || mouse.Map(1) != 0 || mouse.Map(0) != 0 ||
            mouse.Map(24) != (ControllerKeys.DpadRight | ControllerKeys.RStick))
            throw new Exception("Wrong mouse assignment, combination, release or unbind");
        Console.WriteLine("PASS: default bindings, RMB and MMB remap, side buttons, chords and release");
        if (Array.IndexOf(args, "--kalamar") >= 0) CompareReference();
    }
}
