using System;
using System.IO;
using System.Text;
using SOCDforPad;

internal static class Tests
{
    private static int checks;
    private static int mask;

    private static bool Held(int key) { return (mask & key) != 0; }

    private static void Check(float expected, float actual, string test)
    {
        if (expected != actual)
            throw new Exception(test + " expected " + expected + ", got " + actual);
        checks++;
    }

    private static float Step(KeyAxis axis, ref bool recovery, int keys, float raw)
    {
        mask = keys;
        axis.Sample(Held);
        return axis.Held.Resolve(raw, ref recovery);
    }

    private static void Expect(bool ok, string test)
    {
        if (!ok) throw new Exception(test);
        checks++;
    }

    private static string Binding(int index, int key, int axis, int modifier, int edge = 1, int pad = 1, int model = 5)
    {
        string p = "Binding.Bind" + index + ".";
        return p + "Input.Device.DeviceType = 1\n" + p + "Input.Control = 1\n" +
            p + "Input.Number = " + key + "\n" + p + "Input.Modifier = " + edge + "\n" +
            p + "Output.Device.DeviceType = " + model + "\n" + p + "Output.Device.Number = " + pad + "\n" +
            p + "Output.Control = 2\n" + p + "Output.Number = " + axis + "\n" +
            p + "Output.Modifier = " + modifier + "\n" + p + "Id = " + index + "\n";
    }

    private static string Profile(params string[] rows)
    {
        return "System.Version = 4210\nIO.Virtual.vXbox360.Device1.Enabled = TRUE\n" +
            "Binding.Count = " + rows.Length + "\n" + string.Concat(rows);
    }

    private static void ModelTests()
    {
        string mixed = "IO.Virtual.vJoy.Enabled = TRUE\n" + Profile(
            Binding(0, 65, 48, 23), Binding(1, 68, 48, 22),
            Binding(2, 90, 48, 23, 1, 16, 4), Binding(3, 88, 48, 22, 1, 16, 4),
            Binding(4, 68, 48, 23, 1, 1, 4), Binding(5, 65, 48, 22, 1, 1, 4),
            Binding(6, 87, 49, 23, 1, 1, 4), Binding(7, 83, 49, 22, 1, 1, 4),
            Binding(8, 87, 49, 22, 252, 1, 4));
        var both = StickProfile.Parse(new StringReader(mixed), 0, 0);
        Expect(both.Xbox.Output == 1 && !both.Xbox.IsJoy && both.Xbox.Summary == "L1 R1 D0 U0", "vXbox isolated");
        Expect(both.Joy.Output == 1 && both.Joy.IsJoy && both.Joy.Summary == "L1 R1 D1 U1", "vJoy isolated");
        var joy = both.Select("Auto", "Generic", "vJoy Device", true);
        var xbox = both.Select("Auto", "Controller (XBOX 360 For Windows)", null, false);
        Expect(joy == both.Joy && xbox == both.Xbox, "device names take precedence over generic Xbox preset");
        Expect(both.Select("Auto", "v-Joy", null, false) == joy, "v-Joy name");
        Expect(both.Select("Auto", null, "XInput", false) == xbox, "XInput name");
        Expect(both.Select("Auto", "Generic", null, false) == null, "unidentified pad");
        Expect(both.Select("vJoy", "Xbox", null, true) == joy, "force vJoy");
        Expect(both.Select("vXbox", "vJoy", null, false) == xbox, "force vXbox");
        var x = xbox.Axis(0);
        var j = joy.Axis(0);
        x.Sample(k => k == -65);
        j.Sample(k => k == -65);
        Expect(x.Held.HasNegative && !x.Held.HasPositive && j.Held.HasPositive && !j.Held.HasNegative, "same slot and key, opposite binds");
        var last = StickProfile.Parse(new StringReader(mixed), 0, 16);
        Expect(last.Joy.Output == 16 && last.Joy.Summary == "L1 R1 D0 U0" && !last.SameAs(both), "vJoy device 16");
        var disabled = StickProfile.Parse(new StringReader(mixed.Replace("vJoy.Enabled = TRUE", "vJoy.Enabled = FALSE")), 0, 0);
        Expect(disabled.Joy.Summary == "L0 R0 D0 U0" && disabled.Xbox.SameAs(xbox), "disabled vJoy does not affect Xbox");
        var onlyJoy = StickProfile.Parse(new StringReader("IO.Virtual.vXbox360.Enabled = FALSE\n" +
            Profile(Binding(0, 71, 50, 22, 1, 1, 4), Binding(1, 65, 48, 22, 1, 6, 4),
            Binding(2, 66, 48, 22, 1, 17, 4), Binding(3, 70, 49, 22, 1, 12, 4))), 0, 0);
        Expect(onlyJoy.Joy.Output == 6 && onlyJoy.Joy.Summary == "L0 R1 D0 U0" && onlyJoy.Xbox.Summary == "L0 R0 D0 U0", "sparse vJoy output");
        var y = joy.Axis(1);
        int sign = 0;
        bool recovering = false;
        y.Sample(k => k == -87);
        var first = y.Held.Orient(1, ref sign);
        Expect(sign == -1 && first.HasPositive && !first.HasNegative, "DirectInput inverted axis learned");
        y.Sample(k => true);
        Check(-1, y.Held.Orient(0, ref sign).Resolve(0, ref recovering), "inverted down wins");
        y.Sample(k => k == -87);
        Check(1, y.Held.Orient(0, ref sign).Resolve(0, ref recovering), "inverted release restores up");
        sign = 0;
        Expect(y.Held.Orient(-1, ref sign).HasNegative && sign == 1, "normal axis learned");
        sign = 0;
        y.Sample(k => true);
        y.Held.Orient(1, ref sign);
        Expect(sign == 0, "no guessing from opposing keys");
    }

    private static void ProfileTests()
    {
        string path = Path.Combine(Path.GetTempPath(), "socd-" + Guid.NewGuid().ToString("N") + ".vcd");
        var monitor = new ProfileMonitor(0, 0, path);
        Expect(!monitor.Refresh(0, true) && monitor.Current == null, "absent VC");
        string a = Profile(Binding(0, 65, 48, 23), Binding(1, 68, 48, 22),
            Binding(2, 65, 48, 22, 252), Binding(3, 65, 48, 23),
            Binding(4, 21, 48, 23), Binding(5, 21, 49, 23), Binding(6, 87, 49, 22),
            Binding(7, 88, 50, 22), Binding(8, 90, 48, 22, 1, 2));
        try
        {
            File.WriteAllText(path, a, Encoding.UTF8);
            Expect(!monitor.Refresh(0.1f, false), "throttle");
            Expect(monitor.Refresh(1, false) && monitor.Current.Xbox.Summary == "L2 R1 D1 U1", "auto detect, ignore release, trigger, duplicates and second pad");
            KeyAxis x = monitor.Current.Xbox.Axis(0), y = monitor.Current.Xbox.Axis(1);
            x.Sample(k => k == -21);
            y.Sample(k => k == -21);
            Expect(x.Held.HasNegative && y.Held.HasNegative, "Korean diagonal key");
            x.Sample(k => k == -21 || k == -68);
            bool recovery = false;
            Check(1, x.Held.Resolve(0, ref recovery), "mapped right after diagonal");
            Expect(!monitor.Refresh(1.1f, true), "no change on reconnect");
            DateTime stamp = File.GetLastWriteTimeUtc(path);
            File.WriteAllText(path, a.Replace("Number = 68", "Number = 70"), Encoding.UTF8);
            File.SetLastWriteTimeUtc(path, stamp);
            Expect(monitor.Refresh(1.2f, true), "same-length remap on reconnect");
            x = monitor.Current.Xbox.Axis(0);
            x.Sample(k => k == -68);
            Expect(!x.Held.HasPositive, "removed key");
            x.Sample(k => k == -70);
            Expect(x.Held.HasPositive, "added key");
            File.WriteAllText(path, a.Substring(0, a.LastIndexOf("Binding.Bind8.Id", StringComparison.Ordinal)));
            Expect(!monitor.Refresh(3, false) && monitor.Error != null && monitor.Current.Xbox.Summary == "L2 R1 D1 U1", "incomplete write retained previous keys");
            string b = Profile(Binding(0, 70, 48, 23), Binding(1, 71, 48, 22), Binding(2, 72, 48, 22));
            File.WriteAllText(path, b);
            Expect(monitor.Refresh(5, false) && monitor.Error == null && monitor.Current.Xbox.Summary == "L1 R2 D0 U0", "retry, add alias and remove vertical");
            File.WriteAllText(path, Profile());
            Expect(monitor.Refresh(7, false) && monitor.Current.Xbox.Summary == "L0 R0 D0 U0", "empty clears all");
            File.WriteAllText(path, Profile(Binding(0, 70, 48, 22), Binding(1, 70, 48, 23)));
            Expect(!monitor.Refresh(9, false) && monitor.Error != null, "contradictory profile");
            File.WriteAllText(path, a);
            var restart = new ProfileMonitor(2, 0, path);
            Expect(restart.Refresh(0, true) && restart.Current.Xbox.Summary == "L0 R1 D0 U0", "restart and explicit output 2");
            var other = StickProfile.Parse(new StringReader(a.Replace("Device1.Enabled = TRUE",
                "Device1.Enabled = FALSE\nIO.Virtual.vXbox360.Device2.Enabled = TRUE")), 0, 0).Xbox;
            Expect(other.Output == 2 && other.Summary == "L0 R1 D0 U0", "auto output 2");
            var disabled = StickProfile.Parse(new StringReader(a + "IO.Physical.Keyboard.Enabled = FALSE\n"), 1, 0).Xbox;
            Expect(disabled.Summary == "L0 R0 D0 U0", "disabled keyboard");
            File.Delete(path);
            Expect(!restart.Refresh(1, true) && restart.Current != null, "brief profile disappearance");
            Expect(restart.Refresh(4, false) && restart.Current == null, "deleted profile clears stale keys");
            File.WriteAllText(path, a);
            Expect(restart.Refresh(5, false) && restart.Current != null, "profile restored after deletion");
            File.WriteAllText(path, Profile(Binding(0, 67, 48, 22, 1, 3, 4)));
            Expect(restart.Refresh(6, true) && restart.Current.Joy.Output == 3, "hot swap to vJoy");
            File.WriteAllText(path, Profile(Binding(0, 67, 48, 23, 1, 3, 4)));
            Expect(restart.Refresh(7, true) && restart.Current.Joy.Summary == "L1 R0 D0 U0", "vJoy-only mapping change");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    public static void Main(string[] args)
    {
        ProfileTests();
        ModelTests();
        foreach (string path in args)
        {
            var monitor = new ProfileMonitor(0, 0, path);
            Expect(monitor.Refresh(0, true), "Failed to load profile " + monitor.Error);
            Console.WriteLine(Path.GetFileName(path) + " / " + monitor.Current.Xbox.Label + " / " + monitor.Current.Joy.Label);
        }
        var x = new KeyAxis(new int[] { 1, 4, 16 }, new int[] { 2, 8, 32 });
        var y = new KeyAxis(new int[] { 16, 32 }, new int[] { 64 });
        bool rx = false, ry = false;
        Check(0.34f, Step(x, ref rx, 0, 0.34f), "stick preservation");
        Check(-0.7f, Step(x, ref rx, 1, -0.7f), "single key");
        Check(1, Step(x, ref rx, 3, 0), "left then right");
        Check(1, Step(x, ref rx, 3, -1), "held order");
        Check(-1, Step(x, ref rx, 7, 0), "new left alias");
        Check(1, Step(x, ref rx, 3, 0), "release alias, older right wins");
        Check(-1, Step(x, ref rx, 1, 0), "restore left if mapper is neutral");
        Check(-0.8f, Step(x, ref rx, 1, -0.8f), "mapper already restored");
        Check(0, Step(x, ref rx, 0, 0), "release all");
        Check(0, Step(x, ref rx, 3, 1), "unobservable order");
        Check(1, Step(x, ref rx, 2, 0), "release one from tie");
        Check(-1, Step(x, ref rx, 3, 1), "right then left");
        Check(-1, Step(x, ref rx, 1, 0), "release older key");
        Check(0, Step(x, ref rx, 0, 0), "end");
        Check(1, Step(x, ref rx, 66, 1), "start right up X");
        Check(1, Step(y, ref ry, 66, 1), "start right up Y");
        Check(-1, Step(x, ref rx, 82, 0), "diagonal left X");
        Check(-1, Step(y, ref ry, 82, 0), "diagonal down Y");
        Check(1, Step(x, ref rx, 66, 0), "diagonal release X");
        Check(1, Step(y, ref ry, 66, 0), "diagonal release Y");
        x.Reset(); rx = false;
        Check(0, Step(x, ref rx, 3, 1), "no stale winner on focus change");
        var b = new Pair();
        b.Add(true, -2.6); b.Add(false, -0.1); b.Add(false, -5.0);
        Check(-1, b.Resolve(0, ref rx), "shorter button duration wins");
        b.Add(true, -0.02);
        Check(1, b.Resolve(0, ref rx), "newer pad press");
        bool rejected = false;
        try { new KeyAxis(new int[] { 1 }, new int[] { 1 }); }
        catch (ArgumentException) { rejected = true; }
        if (!rejected) throw new Exception("Ambiguous bindings accepted");
        checks++;

        // Compare all eight-sample single-button sequences to an edge-based oracle.
        var simple = new KeyAxis(new int[] { 1 }, new int[] { 2 });
        for (int sequence = 0; sequence < 65536; sequence++)
        {
            simple.Reset();
            rx = false;
            int previous = 0, winner = 0;
            for (int t = 0; t < 8; t++)
            {
                int keys = (sequence >> (2 * t)) & 3;
                int raw = keys == 1 ? -1 : keys == 2 ? 1 : 0;
                if (keys != 3) winner = raw;
                else if (previous == 0) winner = 0;
                else if (previous == 1) winner = 1;
                else if (previous == 2) winner = -1;
                Check(winner, Step(simple, ref rx, keys, raw), "sequence");
                previous = keys;
            }
        }
        Console.WriteLine("PASS  " + checks + " checks, including 65536 eight-sample sequences.");
    }
}
