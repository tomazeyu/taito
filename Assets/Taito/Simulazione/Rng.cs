// Da Kyoudou, commit e477816, src/Kyoudou.Core/Rng.cs
using System;

namespace Taito.Simulazione
{
    /// <summary>
    /// xoshiro256** con stato iniziale espanso dal seed tramite SplitMix64.
    /// Usa solo aritmetica intera a 64 bit: la sequenza e' identica su ogni runtime.
    /// </summary>
    public sealed class Rng : IRng
    {
        private ulong _s0, _s1, _s2, _s3;

        public Rng(int seed)
        {
            ulong x = unchecked((ulong)seed);
            _s0 = SplitMix64(ref x);
            _s1 = SplitMix64(ref x);
            _s2 = SplitMix64(ref x);
            _s3 = SplitMix64(ref x);
        }

        public ulong ProssimoUInt64()
        {
            unchecked
            {
                ulong risultato = RuotaSinistra(_s1 * 5, 7) * 9;
                ulong t = _s1 << 17;

                _s2 ^= _s0;
                _s3 ^= _s1;
                _s1 ^= _s2;
                _s0 ^= _s3;
                _s2 ^= t;
                _s3 = RuotaSinistra(_s3, 45);

                return risultato;
            }
        }

        public double ProssimoDouble()
        {
            // 53 bit alti -> [0, 1)
            return (ProssimoUInt64() >> 11) * (1.0 / 9007199254740992.0);
        }

        public int ProssimoIntero(int max)
        {
            if (max <= 0)
                throw new ArgumentOutOfRangeException(nameof(max), "Il limite deve essere positivo.");

            return (int)(ProssimoDouble() * max);
        }

        public double ProssimaGaussiana()
        {
            // Box-Muller: u1 in (0, 1] per evitare log(0).
            double u1 = 1.0 - ProssimoDouble();
            double u2 = ProssimoDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        private static ulong SplitMix64(ref ulong x)
        {
            unchecked
            {
                x += 0x9E3779B97F4A7C15UL;
                ulong z = x;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        private static ulong RuotaSinistra(ulong x, int k)
        {
            return (x << k) | (x >> (64 - k));
        }
    }
}
