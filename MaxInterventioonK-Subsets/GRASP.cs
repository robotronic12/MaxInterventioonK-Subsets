using System;
using System.Collections.Generic;
using System.Linq;

namespace MaxInterventionK_Subsets
{
    internal class GRASP : AAlgorithm
    {
        private float _alpha;
        private float _beta;
        private int _nIterations;
        private List<GraspType> _graspType;
        private ImprovementType _improvementType;
        private readonly bool _acceptEqual;
        private readonly bool _restartEachIteration;   // true: cada iteración empieza con una construcción nueva

        private readonly int[] _featureCountByElement;
        private readonly long[] _scoreBuffer;

        // Buffers reutilizables (cada instancia de GRASP se ejecuta en un solo hilo)
        private readonly BitSet _allFeatures;
        private BitSet[] _prefix;
        private BitSet[] _suffix;
        private readonly List<int> _inSolBuffer;
        private readonly List<int> _outSolBuffer;
        private readonly List<int> _candidatesBuffer;
        private readonly List<int> _rclBuffer;
        private readonly PriorityList<int> _ranking = new PriorityList<int>();



        public GRASP(Instance instance, float alpha, float beta, int nIterations, List<GraspType> GraspTypes,
             ImprovementType improvementType, bool acceptEqual = true, bool restartEachIteration = true)
        {
            if (alpha > 1)
                throw new ArgumentOutOfRangeException(nameof(alpha), "Alpha must be at most 1");

            _alpha = alpha;
            _beta = beta;
            _nIterations = nIterations;
            _improvementType = improvementType;
            _acceptEqual = acceptEqual;

            _graspType = GraspTypes;

            if (_graspType.Count == 0)
                throw new ArgumentException("At least one GRASP type must be specified", nameof(GraspTypes));

            if (_graspType.Contains(GraspType.GRASP) && _graspType.Contains(GraspType.BiasedGRASP))
                throw new ArgumentException("Cannot specify both GRASP and BiasedGRASP types", nameof(GraspTypes));

            _restartEachIteration = restartEachIteration;

                _algorithmName = _graspType[0].ToString();
            if (_graspType.Contains(GraspType.IteratedGreedy))
            {
                if (!_restartEachIteration) _algorithmName += "Pure";
                if (!_acceptEqual) _algorithmName += "Strict";
            }

            _extraInfo = $"Improvement Type: {_improvementType.ToString()}\n";

            _instance = instance;

            int n = instance.GetElementCount();
            _featureCountByElement = new int[n];
            for (int e = 0; e < n; e++)
                _featureCountByElement[e] = instance.GetFeaturesBitSetByElement(e).Count();
            _scoreBuffer = new long[n];

            _allFeatures = new BitSet(instance.GetFeatureCount());
            _allFeatures.Invert();                       // elemento neutro del AND

            _inSolBuffer = new List<int>(instance.GetK() + 1);
            _outSolBuffer = new List<int>(n);
            _candidatesBuffer = new List<int>(n);
            _rclBuffer = new List<int>(n);

            _bestSolution = new Solution(instance);
        }

        public GRASP(Instance instance, float alpha) :
            this(instance, alpha, -1f, 10, new List<GraspType> { GraspType.GRASP }, ImprovementType.None)
        {
        }

        public GRASP(Instance instance, float alpha, int nIterations, GraspType GraspType) :
            this(instance, alpha, -1f, nIterations, new List<GraspType> { GraspType }, ImprovementType.None)
        {
        }

        public GRASP(Instance instance, float alpha, int nIterations, GraspType GraspType, ImprovementType improvementType) :
            this(instance, alpha, -1f, nIterations, new List<GraspType> { GraspType }, improvementType)
        {
        }

        public override Solution Run()
        {
            // alpha < 0 => alpha aleatorio
            if (_alpha < 0) _alpha = RandomManager.Value();

            if (_graspType.Contains(GraspType.IteratedGreedy))
                return IteratedRun();

            for (int i = 0; i < _nIterations; i++)
            {
                Solution currentSolution = Construct();

                if (_improvementType != ImprovementType.None)
                    currentSolution = Improve(currentSolution);

                UpdateBest(currentSolution);
            }
            return _bestSolution;
        }

        private Solution IteratedRun()
        {
            // beta < 0 => beta aleatorio en [0.1, 0.5)
            if (_beta < 0)
                _beta = 0.1f + 0.4f * RandomManager.Value();

            Solution current = null;

            for (int i = 0; i < _nIterations; i++)
            {
                // Construcción (en cada iteración, o solo en la primera si es IG puro)
                if (_restartEachIteration || current == null)
                {
                    current = Construct();
                    if (_improvementType != ImprovementType.None)
                        current = Improve(current);
                    UpdateBest(current);
                }

                // Un ciclo de destrucción / reconstrucción sobre una copia
                Solution candidate = Destruct(current.Clone(), _beta);
                candidate = Construct(candidate);
                if (_improvementType != ImprovementType.None)
                    candidate = Improve(candidate);

                int candidateValue = candidate.GetMaxInterrsection();
                int currentValue = current.GetMaxInterrsection();
                if (_acceptEqual ? candidateValue >= currentValue : candidateValue > currentValue)
                    current = candidate;

                UpdateBest(current);
            }
            return _bestSolution;
        }

        private void UpdateBest(Solution s)
        {
            // El primer caso evita quedarse con la solución vacía si todas valen 0.
            // No hace falta Clone: ninguna solución se modifica después de pasar por aquí.
            if (_bestSolution.GetElementCount() == 0 ||
                s.GetMaxInterrsection() > _bestSolution.GetMaxInterrsection())
            {
                _bestSolution = s;
            }
        }

        public override void SaveExperimentResults(string path)
        {
            int seed = RandomManager.GetSeed();
            ExperimentResult result = new ExperimentResult(
                _algorithmName,
                _improvementType,
                _alpha,
                _beta,
                _nIterations,
                _bestSolution.GetMaxInterrsection(),
                _elapsedMilliseconds,
                seed);

            result.SaveResultCSV(path);
        }

        // ---------------- Construcción ----------------

        private Solution Construct()
        {
            Solution s = new Solution(_instance);
            return Construct(s);
        }

        private Solution Construct(Solution s)
        {
            int n = _instance.GetElementCount();

            // Candidatos = todos los elementos que no están en la solución (mismo orden que antes)
            List<int> candidates = _candidatesBuffer;
            candidates.Clear();
            for (int e = 0; e < n; e++)
            {
                if (!s.ContainsElement(e))
                    candidates.Add(e);
            }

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
            int g = s.GetElementCount() == 0 ? f : s.GetMaxInterrsectionWithElement(element);
            return g;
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
            List<int> rcl = _rclBuffer;
            rcl.Clear();
            for (int i = 0; i < count; i++)
            {
                if (_scoreBuffer[i] >= threshold)
                    rcl.Add(i);
            }

            if (_graspType.Contains(GraspType.BiasedGRASP))
            {
                // Se insertan barajados: PriorityList desempata por orden de inserción,
                // así los empates quedan en orden aleatorio.
                RandomManager.Shuffle(rcl);

                _ranking.Clear();
                foreach (int pos in rcl)
                    _ranking.Add(pos, (float)_scoreBuffer[pos]);

                double p = Clamp(1.0 - _alpha, 0.05, 0.95);
                int rank = RandomManager.NextGeometric(rcl.Count, p);
                return _ranking.GetElementAt(rank).ElementId;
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

        // Garantiza buffers prefix/suffix para soluciones de k elementos (k + 1 BitSets cada uno).
        private void EnsureLocalSearchBuffers(int k)
        {
            int needed = k + 1;
            int have = _prefix == null ? 0 : _prefix.Length;
            if (have >= needed) return;

            BitSet[] prefix = new BitSet[needed];
            BitSet[] suffix = new BitSet[needed];
            for (int i = 0; i < needed; i++)
            {
                prefix[i] = i < have ? _prefix[i] : new BitSet(_instance.GetFeatureCount());
                suffix[i] = i < have ? _suffix[i] : new BitSet(_instance.GetFeatureCount());
            }
            _prefix = prefix;
            _suffix = suffix;
        }

        // Vecindad swap; solo se aceptan vecinos estrictamente mejores.
        private Solution LocalSearch(Solution current, bool firstImprovement)
        {
            int n = _instance.GetElementCount();

            while (true)
            {
                current.CopyElementsTo(_inSolBuffer);

                _outSolBuffer.Clear();
                for (int i = 0; i < n; i++)
                {
                    if (!current.ContainsElement(i))
                        _outSolBuffer.Add(i);
                }

                RandomManager.Shuffle(_inSolBuffer);
                RandomManager.Shuffle(_outSolBuffer);

                int k = _inSolBuffer.Count;
                EnsureLocalSearchBuffers(k);

                // prefix[i] = AND de los i primeros; suffix[i] = AND desde el i-ésimo hasta el final
                _prefix[0].CopyFrom(_allFeatures);
                for (int i = 0; i < k; i++)
                    _prefix[i + 1].SetAnd(_prefix[i], _instance.GetFeaturesBitSetByElement(_inSolBuffer[i]));

                _suffix[k].CopyFrom(_allFeatures);
                for (int i = k - 1; i >= 0; i--)
                    _suffix[i].SetAnd(_suffix[i + 1], _instance.GetFeaturesBitSetByElement(_inSolBuffer[i]));

                int bestValue = current.GetMaxInterrsection();
                int bestRem = -1, bestAdd = -1;
                bool stop = false;

                for (int i = 0; i < k && !stop; i++)
                {
                    // Cota: añadir un elemento nunca aumenta la intersección
                    if (_prefix[i].AndCount(_suffix[i + 1]) <= bestValue) continue;

                    foreach (int add in _outSolBuffer)
                    {
                        int value = _prefix[i].AndCount(_suffix[i + 1], _instance.GetFeaturesBitSetByElement(add));
                        if (value > bestValue)
                        {
                            bestValue = value;
                            bestRem = _inSolBuffer[i];
                            bestAdd = add;

                            if (firstImprovement)
                            {
                                stop = true;
                                break;
                            }
                        }
                    }
                }

                if (bestRem < 0) return current;

                current = current.Clone();
                current.RemoveElement(bestRem);
                current.AddElement(bestAdd);
            }
        }

        // ---------------- Iterated Greedy ----------------

        private Solution Destruct(Solution currentSolution, float beta)
        {
            int n = Math.Min(Math.Max(1, (int)(_instance.GetK() * beta)), currentSolution.GetElementCount());

            currentSolution.CopyElementsTo(_inSolBuffer);
            RandomManager.Shuffle(_inSolBuffer);

            for (int i = 0; i < n; i++)
                currentSolution.RemoveElement(_inSolBuffer[i]);

            return currentSolution;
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
    BiasedGRASP,
    IteratedGreedy
}

public enum ImprovementType
{
    FirstImprovement,
    BestImprovement,
    None
}