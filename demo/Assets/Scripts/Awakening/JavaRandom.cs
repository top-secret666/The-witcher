namespace Karkas.Awakening
{
    /// <summary>java.util.Random — чтобы точки шума совпали с прототипом.</summary>
    public sealed class JavaRandom
    {
        const long Mask = (1L << 48) - 1;
        const long Multiplier = 0x5DEECE66DL;
        const long Addend = 0xBL;

        long seed;

        public JavaRandom(int seed)
        {
            this.seed = (seed ^ Multiplier) & Mask;
        }

        int Next(int bits)
        {
            seed = (seed * Multiplier + Addend) & Mask;
            return (int)((ulong)seed >> (48 - bits));
        }

        public int NextInt(int bound)
        {
            if (bound <= 0)
                return 0;
            if ((bound & -bound) == bound)
                return (int)((bound * (long)Next(31)) >> 31);

            int bits;
            int val;
            do
            {
                bits = Next(31);
                val = bits % bound;
            }
            while (bits - val + (bound - 1) < 0);
            return val;
        }

        public float NextFloat()
        {
            return Next(24) / (float)(1 << 24);
        }
    }
}
