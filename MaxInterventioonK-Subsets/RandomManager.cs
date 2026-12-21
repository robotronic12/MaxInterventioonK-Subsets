using System;
using System.Collections.Generic;

namespace MaxInterventionK_Subsets
{
    public static class RandomManager
    {
        private static readonly object _sync = new object();
        private static Random _random;
        private static int _seed;

        /// <summary>
        /// Parámetro p que usa RandomType.Geometric cuando no se indica uno explícito.
        /// Mayor p = más sesgo hacia los primeros índices.
        /// </summary>
        public static double DefaultGeometricP { get; set; } = 0.3;

        static RandomManager()
        {
            _seed = 121212;
            _random = new Random(_seed);
        }

        public static void SetSeed(int seed)
        {
            lock (_sync)
            {
                _seed = seed;
                _random = new Random(seed);
            }
        }

        public static int GetSeed()
        {
            lock (_sync)
            {
                return _seed;
            }
        }

        // ---------- Enteros ----------

        public static int Next(int max)
        {
            return Next(max, RandomType.Default);
        }

        public static int Next(int max, RandomType randomType)
        {
            lock (_sync)
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return GeometricUnsafe(max, DefaultGeometricP);

                    case RandomType.Default:
                        return _random.Next(max);

                    default:
                        throw new NotImplementedException();
                }
            }
        }

        public static int Next(int min, int max)
        {
            return Next(min, max, RandomType.Default);
        }

        public static int Next(int min, int max, RandomType randomType)
        {
            lock (_sync)
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return min + GeometricUnsafe(max - min, DefaultGeometricP);

                    case RandomType.Default:
                        return _random.Next(min, max);

                    default:
                        throw new NotImplementedException();
                }
            }
        }

        /// <summary>
        /// NUEVA. Devuelve un índice en [0, max) con distribución geométrica truncada.
        /// P(i) es proporcional a (1-p)^i. p cercano a 1 => casi siempre 0; p cercano a 0 => casi uniforme.
        /// </summary>
        public static int NextGeometric(int max, double p)
        {
            lock (_sync)
            {
                return GeometricUnsafe(max, p);
            }
        }

        // ---------- Reales ----------

        public static float Value()
        {
            return Value(RandomType.Default);
        }

        public static float Value(RandomType randomType)
        {
            return (float)ValueDouble(randomType);
        }

        public static double ValueDouble()
        {
            return ValueDouble(RandomType.Default);
        }

        public static double ValueDouble(RandomType randomType)
        {
            lock (_sync)
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return Math.Min(_random.NextDouble(), _random.NextDouble());

                    case RandomType.Default:
                        return _random.NextDouble();

                    default:
                        throw new NotImplementedException();
                }
            }
        }

        // ---------- Otros ----------

        public static bool Bool()
        {
            lock (_sync)
            {
                return _random.Next(0, 2) == 1;
            }
        }

        /// <summary>
        /// NUEVA. Mezcla una lista in-place (Fisher-Yates) con el generador compartido.
        /// </summary>
        public static void Shuffle<T>(IList<T> list)
        {
            lock (_sync)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    T tmp = list[i];
                    list[i] = list[j];
                    list[j] = tmp;
                }
            }
        }

        // ---------- Internos (siempre llamados dentro del lock) ----------

        // Geométrica truncada por transformada inversa: sin acumular masa en el último índice.
        private static int GeometricUnsafe(int max, double p)
        {
            if (max <= 0)
                throw new ArgumentOutOfRangeException(nameof(max), "max debe ser > 0");

            if (max == 1)
                return 0;

            if (p <= 0.0)
                return _random.Next(max);          // sin sesgo

            if (p >= 1.0)
                return 0;                          // siempre el mejor

            double q = 1.0 - p;
            double u = _random.NextDouble();       // [0,1)
            double tail = 1.0 - Math.Pow(q, max);  // masa acumulada hasta max-1

            int r = (int)Math.Floor(Math.Log(1.0 - u * tail) / Math.Log(q));
            return Math.Max(0, Math.Min(r, max - 1));
        }
    }

    public enum RandomType
    {
        Default,
        Geometric
    }
}