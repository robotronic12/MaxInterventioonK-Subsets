using System;
using System.Collections.Generic;
using System.Linq;

namespace MaxInterventionK_Subsets
{
    internal class GRASP : AAlgorithm
    {
        private float _alpha;
        private int _nIterations;
        private GraspType _graspType;
        private ImprovementType _improvementType;

        // Función greedy: g(e) = |intersección actual ∩ F(e)|, desempatada por |F(e)|.
        private readonly int[] _featureCountByElement;
        private readonly long _scoreBase;
        private readonly bool _useTieBreak;   // pon false para medir el efecto del desempate
        private readonly long[] _scoreBuffer;

        public GRASP(Instance instance, float alpha, int nIterations, GraspType GraspType, ImprovementType improvementType)
        {
            if (alpha > 1)
                throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha must be at most 1");

            _alpha = alpha;
            _nIterations = nIterations;
            _graspType = GraspType;
            _improvementType = improvementType;

            _algorithmName = _graspType.ToString();
            _extraInfo = $"Improvement Type: {_improvementType.ToString()}\n";

            _instance = instance;

            if (_alpha < 0)                   // alpha < 0 => alpha aleatorio
                _alpha = RandomManager.Value();

            int n = instance.GetElementCount();
            _featureCountByElement = new int[n];
            for (int e = 0; e < n; e++)
                _featureCountByElement[e] = instance.GetFeaturesBitSetByElement(e).Count();

            _scoreBase = instance.GetFeatureCount() + 1;
            // La prioridad de PriorityList es float: la puntuación debe ser exacta (< 2^24)
            _useTieBreak = _scoreBase * _scoreBase < (1L << 24);
            _useTieBreak = false;
            _scoreBuffer = new long[n];

            _bestSolution = new Solution(instance);
        }

        public GRASP(Instance instance, float alpha) :
            this(instance, alpha, 100, GraspType.GRASP, ImprovementType.None)
        {
        }

        public GRASP(Instance instance, float alpha, int nIterations, GraspType GraspType) :
            this(instance, alpha, nIterations, GraspType, ImprovementType.None)
        {
        }

        public override Solution Run()
        {
            for (int i = 0; i < _nIterations; i++)
            {
                Solution currentSolution = Construct();

                if (_improvementType != ImprovementType.None)
                    currentSolution = Improve(currentSolution);

                // El primer caso evita quedarse con la solución vacía si todas valen 0
                if (_bestSolution.GetElementCount() == 0 ||
                    currentSolution.GetMaxInterrsection() > _bestSolution.GetMaxInterrsection())
                {
                    _bestSolution = currentSolution;
                }
            }
            return _bestSolution;
        }

        public override void SaveExperimentResults(string path)
        {
            ExperimentResult result = new ExperimentResult(
                _algorithmName,
                _improvementType,
                _alpha,
                _nIterations,
                _bestSolution.GetMaxInterrsection(),
                _bestSolution.GetElementCount(),
                _elapsedMilliseconds);

            result.SaveResultCSV(path);
        }

        // ---------------- Construcción ----------------

        private Solution Construct()
        {
            Solution s = new Solution(_instance);
            List<int> candidates = new List<int>(Enumerable.Range(0, _instance.GetElementCount()));

            // Todos los elementos, incluido el primero, salen de la RCL
            while (s.GetElementCount() < _instance.GetK() && candidates.Count > 0)
            {
                int pos = SelectCandidatePosition(s, candidates);
                int chosen = candidates[pos];

                int last = candidates.Count - 1;      // borrado O(1) por intercambio
                candidates[pos] = candidates[last];
                candidates.RemoveAt(last);

                s.AddElement(chosen);
            }

            return s;
        }

        private long GetScore(Solution s, int element)
        {
            int f = _featureCountByElement[element];

            // Solución vacía: la intersección "actual" son todas las características,
            // así que g(e) = |F(e)|.
            int g = s.GetElementCount() == 0 ? f : s.GetMaxInterrsectionWithElement(element);

            return _useTieBreak ? g * _scoreBase + f : g;
        }

        // Devuelve la posición (dentro de candidates) del elemento elegido.
        private int SelectCandidatePosition(Solution s, List<int> candidates)
        {
            int count = candidates.Count;
            long min = long.MaxValue, max = long.MinValue;

            for (int i = 0; i < count; i++)
            {
                long score = GetScore(s, candidates[i]);
                _scoreBuffer[i] = score;
                if (score < min) min = score;
                if (score > max) max = score;
            }

            // RCL por umbral: alpha = 0 => greedy puro, alpha = 1 => aleatorio
            double threshold = max - _alpha * (max - min);
            List<int> rcl = new List<int>();
            for (int i = 0; i < count; i++)
            {
                if (_scoreBuffer[i] >= threshold)
                    rcl.Add(i);
            }

            if (_graspType == GraspType.BiasedGRASP)
            {
                // Se insertan barajados: PriorityList desempata por orden de inserción,
                // así los empates quedan en orden aleatorio.
                RandomManager.Shuffle(rcl);

                PriorityList<int> ranking = new PriorityList<int>();
                foreach (int pos in rcl)
                    ranking.Add(pos, (float)_scoreBuffer[pos]);

                double p = Clamp(1.0 - _alpha, 0.05, 0.95);
                int rank = RandomManager.NextGeometric(rcl.Count, p);
                return ranking.GetElementAt(rank).ElementId;
            }

            return rcl[RandomManager.Next(rcl.Count, RandomType.Default)];
        }

        // ---------------- Búsqueda local ----------------

        private Solution Improve(Solution s)
        {
            switch (_improvementType)
            {
                case ImprovementType.FirstImprovement: return LocalSearch(s, true);
                case ImprovementType.BestImprovement: return LocalSearch(s, false);
                default: throw new InvalidOperationException($"Invalid improvement type {_improvementType}");
            }
        }

        // Vecindad swap; solo se aceptan vecinos estrictamente mejores.
        private Solution LocalSearch(Solution current, bool firstImprovement)
        {
            int n = _instance.GetElementCount();
            BitSet all = new BitSet(_instance.GetFeatureCount());
            all.Invert();                                   // elemento neutro del AND

            while (true)
            {
                List<int> inSol = current.GetElements().ToList();
                List<int> outSol = Enumerable.Range(0, n).Where(i => !current.ContainsElement(i)).ToList();
                RandomManager.Shuffle(inSol);
                RandomManager.Shuffle(outSol);

                int k = inSol.Count;
                BitSet[] prefix = new BitSet[k + 1];
                BitSet[] suffix = new BitSet[k + 1];
                prefix[0] = all;
                suffix[k] = all;
                for (int i = 0; i < k; i++)
                {
                    prefix[i + 1] = prefix[i].Clone();
                    prefix[i + 1].AndWith(_instance.GetFeaturesBitSetByElement(inSol[i]));
                }
                for (int i = k - 1; i >= 0; i--)
                {
                    suffix[i] = suffix[i + 1].Clone();
                    suffix[i].AndWith(_instance.GetFeaturesBitSetByElement(inSol[i]));
                }

                int bestValue = current.GetMaxInterrsection();
                int bestRem = -1, bestAdd = -1;
                bool stop = false;

                for (int i = 0; i < k && !stop; i++)
                {
                    // Cota: añadir un elemento nunca aumenta la intersección
                    if (prefix[i].AndCount(suffix[i + 1]) <= bestValue) continue;

                    foreach (int add in outSol)
                    {
                        int value = prefix[i].AndCount(suffix[i + 1], _instance.GetFeaturesBitSetByElement(add));
                        if (value > bestValue)
                        {
                            bestValue = value; bestRem = inSol[i]; bestAdd = add;
                            if (firstImprovement) { stop = true; break; }
                        }
                    }
                }

                if (bestRem < 0) return current;

                current = current.Clone();
                current.RemoveElement(bestRem);
                current.AddElement(bestAdd);
            }
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Min(max, Math.Max(min, value));
        }
    }
}

public enum GraspType
{
    GRASP,
    BiasedGRASP
}

public enum ImprovementType
{
    FirstImprovement,
    BestImprovement,
    None
}

