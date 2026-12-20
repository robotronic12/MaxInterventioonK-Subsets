using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace MaxInterventionK_Subsets
{
    internal class GRASP : AAlgorithm
    {
        private float _alpha;
        private int _nIterations;
        private int _nImprovements;
        private GraspType _graspType;
        private ImprovementType _improvementType;
        private RandomType _randomType = RandomType.Default;

        public GRASP(Instance instance, float alpha, int nIterations, int nImprovements, GraspType GraspType, ImprovementType improvementType) 
        {
            if (alpha > 1)
                throw new ArgumentOutOfRangeException(nameof(_alpha), "Alpha must be lower than 1");

            _alpha = alpha;
            _nIterations = nIterations;
            _nImprovements = nImprovements;
            _graspType = GraspType;
            _improvementType = improvementType;

            _algorithmName = _graspType.ToString();
            _extraInfo = $"Improvement Type: {_improvementType.ToString()}\n";

            _instance = instance;

            if (_alpha < 0)
                _alpha = RandomManager.Value();    
            
            if(_graspType == GraspType.BiasedGRASP)
                _randomType = RandomType.Geometric;

            _bestSolution = new Solution(instance);
        }

        public GRASP(Instance instance, float alpha) : 
            this(instance, alpha, 100, 1, GraspType.GRASP, ImprovementType.None)
        {
        }

        public GRASP(Instance instance, float alpha, int nIterations, GraspType GraspType) :
            this(instance, alpha, nIterations, -1, GraspType, ImprovementType.None)
        {
        }

        public override Solution Run()
        {
            for (int i = 0; i < _nIterations; i++)
            {
                Solution currentSolution = Construct();

                if(_improvementType != ImprovementType.None)
                    currentSolution = Improve(currentSolution);

                if (currentSolution.GetMaxInterrsection() > _bestSolution.GetMaxInterrsection())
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
                _improvementType.ToString(), 
                _alpha, 
                _nIterations, 
                _nImprovements, 
                _bestSolution.GetMaxInterrsection(), 
                _bestSolution.GetElementCount(), 
                _elapsedMilliseconds);

            result.SaveResultCSV(path);
        }

        private Solution Construct()
        {
            Solution s = new Solution(_instance);
            var candidateList = new HashSet<int>(Enumerable.Range(0, _instance.GetElementCount()));
            AddRandomElementToSolution(s, candidateList);
            CompleteSolution(s, candidateList);
            return s;
        }

        private void CompleteSolution(Solution s, HashSet<int> candidateList)
        {
            while (s.GetElementCount() < _instance.GetK() && candidateList.Count > 0)
            {
                var scored = new List<(int id, int g)>(candidateList.Count);
                int gMin = int.MaxValue, gMax = int.MinValue;
                foreach (int i in candidateList)
                {
                    int g = GetGreedyValue(s, i);
                    scored.Add((i, g));
                    if (g < gMin) gMin = g;
                    if (g > gMax) gMax = g;
                }

                float threshold = gMax - _alpha * (gMax - gMin);   // umbral clásico
                var rcl = scored.Where(x => x.g >= threshold).ToList();

                int idx;
                if (_graspType == GraspType.BiasedGRASP)
                {
                    rcl.Sort((a, b) => b.g.CompareTo(a.g));
                    double p = Clamp(1.0 - _alpha, 0.05, 0.95);
                    idx = RandomManager.NextGeometric(rcl.Count, p);
                }
                else
                {
                    idx = RandomManager.Next(rcl.Count, RandomType.Default);
                }

                int chosen = rcl[idx].id;
                candidateList.Remove(chosen);
                s.AddElement(chosen);
            }
        }

        private Solution Improve(Solution solution)
        {
            Solution bestSol = solution.Clone();

            for (int impAtempts = 0; impAtempts < _nImprovements; impAtempts++)
            {
                switch(_improvementType)
                {
                    case ImprovementType.FirstImprovement:
                        bestSol = FirstImprove(bestSol.Clone());
                        break;

                    case ImprovementType.BestImprovement:
                        bestSol = BestImprove(bestSol.Clone());
                        break;

                    default:
                        throw new InvalidOperationException($"Error: Invalid improvement type {_improvementType}");
                }
            }

            return bestSol;
        }

        private Solution FirstImprove(Solution s) => LocalSearch(s, true);
        private Solution BestImprove(Solution s) => LocalSearch(s, false);

        private Solution LocalSearch(Solution current, bool firstImprovement)
        {
            int n = _instance.GetElementCount();
            bool improved;

            do
            {
                improved = false;
                int bestValue = current.GetMaxInterrsection();
                int bestRem = -1, bestAdd = -1;

                List<int> inSol = current.GetElements().ToList();
                List<int> outSol = Enumerable.Range(0, n).Where(i => !current.ContainsElement(i)).ToList();
                RandomManager.Shuffle(inSol);
                RandomManager.Shuffle(outSol);

                bool stop = false;
                foreach (int rem in inSol)
                {
                    BitSet without = IntersectionExcept(inSol, rem);

                    foreach (int add in outSol)
                    {
                        int value = without.AndCount(_instance.GetFeaturesBitSetByElement(add));

                        if (value > bestValue)
                        {
                            bestValue = value; bestRem = rem; bestAdd = add;
                            if (firstImprovement) { stop = true; break; }
                        }
                    }
                    if (stop) break;
                }

                if (bestRem >= 0)
                {
                    current = current.Clone();
                    current.RemoveElement(bestRem);
                    current.AddElement(bestAdd);
                    improved = true;
                }
            } while (improved);

            return current;
        }

        private BitSet IntersectionExcept(List<int> elements, int excluded)
        {
            BitSet result = null;
            foreach (int e in elements)
            {
                if (e == excluded) continue;
                if (result == null) result = _instance.GetFeaturesBitSetByElement(e).Clone();
                else result.AndWith(_instance.GetFeaturesBitSetByElement(e));
            }
            return result ?? new BitSet(_instance.GetFeatureCount());
        }

        private int GetGreedyValue(Solution solution, int elementId)
        {
            return solution.GetMaxInterrsectionWithElement(elementId);
        }

        private int AddRandomElementToSolution(Solution s, HashSet<int> candidateList)
        {
            if (candidateList.Count == 0)
                return -1;

            int index = RandomManager.Next(candidateList.Count, _randomType);
            int element = candidateList.ElementAt(index);

            candidateList.Remove(element);
            s.AddElement(element);

            return element;
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Min(max, Math.Max(min, value));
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
}
