using System;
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

    public static void Main()
    {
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
