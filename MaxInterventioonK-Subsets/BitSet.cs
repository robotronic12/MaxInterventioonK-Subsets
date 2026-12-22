using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaxInterventionK_Subsets
{
    internal class BitSet
    {
        private const int BITS_PER_WORD = 64;

        private readonly ulong[] _words;
        private readonly int _bitsCount;

        public BitSet(int bitsCount)
        {
            if (bitsCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bitsCount));
            }

            _bitsCount = bitsCount;

            int wordCount = (bitsCount + BITS_PER_WORD - 1) / BITS_PER_WORD;

            _words = new ulong[wordCount];
        }

        private BitSet(int bitsCount, ulong[] words)
        {
            _bitsCount = bitsCount;
            _words = words;
        }

        /// <summary>
        /// Sets the bit with the specified ID.
        /// </summary>
        /// <param name="id">The ID of the bit to set.</param>
        public void Set(int id)
        {
            ValidateId(id);

            int wordIndex = id / BITS_PER_WORD;
            int bitIndex = id % BITS_PER_WORD;

            _words[wordIndex] |= 1UL << bitIndex;
        }

        /// <summary>
        /// Clears the bit with the specified ID.
        /// </summary>
        /// <param name="id">The ID of the bit to clear.</param>
        public void Clear(int id)
        {
            ValidateId(id);

            int wordIndex = id / BITS_PER_WORD;
            int bitIndex = id % BITS_PER_WORD;

            _words[wordIndex] &= ~(1UL << bitIndex);
        }

        /// <summary>
        /// Checks if the bit with the specified ID is set.
        /// </summary>
        /// <param name="id">The ID of the bit to check.</param>
        /// <returns>True if the bit is set; otherwise, false.</returns>
        public bool Contains(int id)
        {
            ValidateId(id);

            int wordIndex = id / BITS_PER_WORD;
            int bitIndex = id % BITS_PER_WORD;

            return (_words[wordIndex] & (1UL << bitIndex)) != 0;
        }

        /// <summary>
        /// Performs a bitwise AND operation with another BitSet.
        /// </summary>
        /// <param name="other">The other BitSet to perform the AND operation with.</param>
        /// <exception cref="ArgumentNullException">Thrown if the other BitSet is null.</exception>
        /// <exception cref="ArgumentException">Thrown if the other BitSet has a different size.</exception>
        public void AndWith(BitSet other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            if (_bitsCount != other._bitsCount)
            {
                throw new ArgumentException(
                    "The bit sets must have the same size.");
            }

            for (int i = 0; i < _words.Length; i++)
            {
                _words[i] &= other._words[i];
            }
        }

        /// <summary>
        /// Performs a bitwise OR operation with another BitSet.
        /// </summary>
        /// <param name="other">The other BitSet to perform the OR operation with.</param>
        /// <exception cref="ArgumentNullException">Thrown if the other BitSet is null.</exception>
        /// <exception cref="ArgumentException">Thrown if the other BitSet has a different size.</exception>
        public void OrWith(BitSet other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }
            if (_bitsCount != other._bitsCount)
            {
                throw new ArgumentException(
                    "The bit sets must have the same size.");
            }
            for (int i = 0; i < _words.Length; i++)
            {
                _words[i] |= other._words[i];
            }
        }

        /// <summary>
        /// Inverts all bits in the BitSet (1 becomes 0 and 0 becomes 1).
        /// </summary>
        public void Invert()
        {
            for (int i = 0; i < _words.Length; i++)
                _words[i] = ~_words[i];

            int lastBits = _bitsCount % BITS_PER_WORD;
            if (lastBits != 0)
                _words[_words.Length - 1] &= (1UL << lastBits) - 1;
        }

        /// <summary>
        /// Creates a copy of the current BitSet.
        /// </summary>
        /// <returns>A new BitSet that is a copy of the current BitSet.</returns>
        public BitSet Clone()
        {
            ulong[] wordsCopy =
                new ulong[_words.Length];

            Array.Copy(
                _words,
                wordsCopy,
                _words.Length);

            return new BitSet(
                _bitsCount,
                wordsCopy);
        }

        /// <summary>
        /// Counts the number of bits that are set to 1.
        /// </summary>
        /// <returns>The number of bits that are set to 1.</returns>
        public int Count()
        {
            int count = 0;
            for (int i = 0; i < _words.Length; i++)
            {
                ulong value = _words[i];
                while (value != 0)
                {
                    value &= value - 1;
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Counts the Interescting 1's between this bitset and the other bitset
        /// </summary>
        /// <param name="other">The other bitset to count from</param>
        /// <returns>the count of intersecting 1's</returns>
        public int AndCount(BitSet other)
        {
            int count = 0;
            for (int i = 0; i < _words.Length; i++)
            {
                ulong value = _words[i] & other._words[i];
                while (value != 0)
                {
                    value &= value - 1;
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// cuenta bits de (this & a & b) sin asignar memoria
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public int AndCount(BitSet a, BitSet b)
        {
            int count = 0;
            for (int i = 0; i < _words.Length; i++)
            {
                ulong v = _words[i] & a._words[i] & b._words[i];
                while (v != 0) { v &= v - 1; count++; }
            }
            return count;
        }

        /// <summary>
        /// Creates a list of IDs for the bits that are set to 1.
        /// </summary>
        /// <returns>A read-only list of IDs for the bits that are set to 1.</returns>
        public IReadOnlyList<int> GetIdList()
        {
            List<int> idList =
                new List<int>();

            for (int i = 0; i < _bitsCount; i++)
            {
                if (Contains(i))
                {
                    idList.Add(i);
                }
            }

            return idList;
        }

        /// <summary>
        /// Checks if all bits are set to 1.
        /// </summary>
        /// <returns>True if all bits are set to 1; otherwise, false.</returns>
        public bool AreAllOnes()
        {
            if (_bitsCount == 0)
            {
                return true;
            }

            int lastWordIndex = _bitsCount / BITS_PER_WORD;
            int lastBitIndex = _bitsCount % BITS_PER_WORD;

            // Check all complete words
            for (int i = 0; i < lastWordIndex; i++)
            {
                if (_words[i] != ulong.MaxValue)
                {
                    return false;
                }
            }

            // Check the last word (might not be completely filled)
            if (lastBitIndex == 0)
            {
                return _words[lastWordIndex] == ulong.MaxValue;
            }

            ulong mask = (1UL << lastBitIndex) - 1;
            return (_words[lastWordIndex] & mask) == mask;
        }

        /// <summary>
        /// Checks if all bits are set to 0.
        /// </summary>
        /// <returns>True if all bits are set to 0; otherwise, false.</returns>
        public bool AreAllZeros()
        {
            foreach (ulong word in _words)
            {
                if (word != 0)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Copia el contenido de otro BitSet del mismo tamaño.</summary>
        public void CopyFrom(BitSet other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (_bitsCount != other._bitsCount) throw new ArgumentException("The bit sets must have the same size.");
            Array.Copy(other._words, _words, _words.Length);
        }

        /// <summary>this = a AND b, en una sola pasada y sin asignar memoria.</summary>
        public void SetAnd(BitSet a, BitSet b)
        {
            if (_bitsCount != a._bitsCount || _bitsCount != b._bitsCount)
                throw new ArgumentException("The bit sets must have the same size.");

            for (int i = 0; i < _words.Length; i++)
                _words[i] = a._words[i] & b._words[i];
        }

        private void ValidateId(int id)
        {
            if (id < 0 ||
                id >= _bitsCount)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(id));
            }
        }
    }
}
