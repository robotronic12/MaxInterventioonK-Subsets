using System;
using System.Collections.Generic;

namespace MaxInterventionK_Subsets
{
    public static class RandomManager
    {
        private const int DEFAULT_BASE_SEED = 121212;

        // Semilla "del experimento", compartida por todos los hilos.
        // Solo se cambia entre rondas, desde el hilo principal.
        private static volatile int _baseSeed = DEFAULT_BASE_SEED;

        // Un generador por hilo: sin locks y sin que los hilos se pisen.
        [ThreadStatic] private static Random _random;

        /// <summary>
        /// Parámetro p que usa RandomType.Geometric cuando no se indica uno explícito.
        /// Mayor p = más sesgo hacia los primeros índices.
        /// </summary>
        public static double DefaultGeometricP { get; set; } = 0.3;

        public static int BaseSeed
        {
            get { return _baseSeed; }
            set { _baseSeed = value; }
        }

        private static Random R
        {
            get
            {
                if (_random == null)
                    _random = new Random(_baseSeed);
                return _random;
            }
        }

        // ---------- Semillas ----------

        /// <summary>Semilla del experimento (la que se guarda en el CSV).</summary>
        public static int GetSeed()
        {
            return _baseSeed;
        }

        /// <summary>
        /// Define la semilla base y reinicia el generador del hilo actual.
        /// Llamar solo desde el hilo principal, entre rondas.
        /// </summary>
        public static void SetSeed(int seed)
        {
            _baseSeed = seed;
            _random = new Random(seed);
        }

        /// <summary>
        /// Reinicia el generador del hilo actual con una semilla derivada de la semilla base y de una
        /// clave (p. ej. el nombre de la instancia). Misma clave + misma semilla base => misma secuencia,
        /// independientemente de los hilos y del orden de ejecución.
        /// </summary>
        public static void SeedFor(string key)
        {
            _random = new Random(unchecked(_baseSeed + StableHash(key)));
        }

        /// <summary>Hash FNV-1a, estable entre ejecuciones y plataformas (string.GetHashCode no lo es).</summary>
        public static int StableHash(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text)
                {
                    hash ^= c;
                    hash *= 16777619;
                }
                return (int)hash;
            }
        }

        // ---------- Enteros ----------

        public static int Next(int max)
        {
            return Next(max, RandomType.Default);
        }

        public static int Next(int max, RandomType randomType)
        {
            switch (randomType)
            {
                case RandomType.Geometric:
                    return Geometric(max, DefaultGeometricP);

                case RandomType.Default:
                    return R.Next(max);

                default:
                    throw new NotImplementedException();
            }
        }

        public static int Next(int min, int max)
        {
            return Next(min, max, RandomType.Default);
        }

        public static int Next(int min, int max, RandomType randomType)
        {
            switch (randomType)
            {
                case RandomType.Geometric:
                    return min + Geometric(max - min, DefaultGeometricP);

                case RandomType.Default:
                    return R.Next(min, max);

                default:
                    throw new NotImplementedException();
            }
        }

        /// <summary>
        /// Devuelve un índice en [0, max) con distribución geométrica truncada.
        /// P(i) es proporcional a (1-p)^i. p cercano a 1 => casi siempre 0; p cercano a 0 => casi uniforme.
        /// </summary>
        public static int NextGeometric(int max, double p)
        {
            return Geometric(max, p);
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
            Random r = R;

            switch (randomType)
            {
                case RandomType.Geometric:
                    return Math.Min(r.NextDouble(), r.NextDouble());

                case RandomType.Default:
                    return r.NextDouble();

                default:
                    throw new NotImplementedException();
            }
        }

        // ---------- Otros ----------

        public static bool Bool()
        {
            return R.Next(0, 2) == 1;
        }

        /// <summary>
        /// Mezcla una lista in-place (Fisher-Yates) con el generador del hilo.
        /// </summary>
        public static void Shuffle<T>(IList<T> list)
        {
            Random r = R;

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        // ---------- Internos ----------

        // Geométrica truncada por transformada inversa: sin acumular masa en el último índice.
        private static int Geometric(int max, double p)
        {
            if (max <= 0)
                throw new ArgumentOutOfRangeException(nameof(max), "max debe ser > 0");

            if (max == 1)
                return 0;

            Random r = R;

            if (p <= 0.0)
                return r.Next(max);                // sin sesgo

            if (p >= 1.0)
                return 0;                          // siempre el mejor

            double q = 1.0 - p;
            double u = r.NextDouble();             // [0,1)
            double tail = 1.0 - Math.Pow(q, max);  // masa acumulada hasta max-1

            int idx = (int)Math.Floor(Math.Log(1.0 - u * tail) / Math.Log(q));
            return Math.Max(0, Math.Min(idx, max - 1));
        }
    }

    public enum RandomType
    {
        Default,
        Geometric
    }
}