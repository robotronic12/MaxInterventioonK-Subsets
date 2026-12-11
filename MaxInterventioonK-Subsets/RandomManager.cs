using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MaxInterventioonK_Subsets
{
    public static class RandomManager
    {
        private static readonly ReaderWriterLockSlim _lock = new ReaderWriterLockSlim();
        private static Random _random;
        private static int _seed;
        private static RandomType _randomType;

        static RandomManager()
        {
            _seed = 121212;
            _random = new Random(_seed);
        }

        public static void SetSeed(int seed)
        {
            _lock.EnterWriteLock();
            try
            {
                _random = new Random(seed);
                _seed = seed;
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        public static int GetSeed()
        {
            _lock.EnterReadLock();
            try
            {
                return _seed;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public static int Next(int max)
        {
            return Next(max, RandomType.Default);
        }

        public static int Next(int max, RandomType randomType)
        {
            _lock.EnterReadLock();
            try
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return Math.Min(_random.Next(max), _random.Next(max));

                    case RandomType.Default:
                        return _random.Next(max);

                    default:
                        throw new NotImplementedException();
                }
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public static int Next(int min, int max)
        {
            return Next(min, max, RandomType.Default);
        }

        public static int Next(int min, int max, RandomType randomType)
        {
            _lock.EnterReadLock();
            try
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return Math.Min(_random.Next(min, max), _random.Next(min, max));

                    case RandomType.Default:
                        return _random.Next(min, max);

                    default:
                        throw new NotImplementedException();
                }
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public static float Value()
        {
            return Value(RandomType.Default);
        }

        public static float Value(RandomType randomType)
        {
            _lock.EnterReadLock();
            try
            {
                switch (randomType)
                {
                    case RandomType.Geometric:
                        return Math.Min((float)_random.NextDouble(), (float)_random.NextDouble());

                    case RandomType.Default:
                        return (float)_random.NextDouble();

                    default:
                        throw new NotImplementedException();
                }
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public static double ValueDouble()
        {
            return ValueDouble(RandomType.Default);
        }

        public static double ValueDouble(RandomType randomType)
        {
            _lock.EnterReadLock();
            try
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
            finally
            {
                _lock.ExitReadLock();
            }
        }

        public static bool Bool()
        {
            _lock.EnterReadLock();
            try
            {
                return _random.Next(0, 2) == 1;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }
    }

    public enum RandomType
    {
        Default,
        Geometric
    }
}
