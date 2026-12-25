using System;

namespace SOCDforPad
{
    // One negative/positive pair. Larger stamps mean a more recent press.
    // Each held key keeps its own stamp, including alternate and diagonal binds.
    internal struct Pair
    {
        internal double Negative, Positive;
        internal bool HasNegative, HasPositive;

        internal void Add(bool positive, double stamp)
        {
            if (positive)
            {
                if (!HasPositive || stamp > Positive) Positive = stamp;
                HasPositive = true;
            }
            else
            {
                if (!HasNegative || stamp > Negative) Negative = stamp;
                HasNegative = true;
            }
        }

        // vJoy exposes generic axes. Learn the game's sign from an unopposed
        // direction before applying priority, including inverted DirectInput Y.
        internal Pair Orient(float original, ref int sign)
        {
            if (sign == 0 && HasNegative != HasPositive && Math.Abs(original) > 0.5f)
                sign = (original > 0f) == HasPositive ? 1 : -1;
            if (sign >= 0) return this;
            return new Pair { HasNegative = HasPositive, HasPositive = HasNegative,
                Negative = Positive, Positive = Negative };
        }

        internal float Resolve(float original, ref bool recovering)
        {
            if (HasNegative && HasPositive)
            {
                recovering = true;
                // An equal timestamp means there was no observable order.
                return Positive > Negative ? 1f : Negative > Positive ? -1f : 0f;
            }
            if (!HasNegative && !HasPositive) recovering = false;
            if (!recovering) return original;

            // Some mappers still report neutral after the winning key is released.
            // Keep a valid same-direction analog value if the mapper restored it.
            int direction = HasPositive ? 1 : -1;
            return original * direction > 0.5f ? original : direction;
        }
    }

    internal sealed class KeyAxis
    {
        private readonly int[] codes;
        private readonly long[] since;
        private readonly int split;
        private long tick;
        internal Pair Held { get; private set; }

        internal KeyAxis(int[] negative, int[] positive)
        {
            split = negative.Length;
            codes = new int[split + positive.Length];
            negative.CopyTo(codes, 0);
            positive.CopyTo(codes, split);
            since = new long[codes.Length];
            for (int i = 0; i < split; i++)
                if (Array.IndexOf(positive, codes[i]) >= 0)
                    throw new ArgumentException("A key is bound to both directions of one axis.");
        }

        internal void Sample(Func<int, bool> down)
        {
            tick++;
            Pair pair = new Pair();
            for (int i = 0; i < codes.Length; i++)
            {
                if (!down(codes[i])) { since[i] = 0; continue; }
                if (since[i] == 0) since[i] = tick;
                pair.Add(i >= split, since[i]);
            }
            Held = pair;
        }

        internal void Reset()
        {
            Array.Clear(since, 0, since.Length);
            tick = 0;
            Held = new Pair();
        }
    }
}
