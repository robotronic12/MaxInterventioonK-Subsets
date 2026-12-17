using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using MaxInterventioonK_Subsets;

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

            HashSet<int> candidateList = new HashSet<int>();
            for (int i = 0; i < _instance.GetElementCount(); i++)
            {
                candidateList.Add(i);
            }

            AddRandomElementToSolution(s, candidateList);
            CalculateNextElement(s, candidateList);

            return s;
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

        // NO ESTÁ TERMINADO, HAY  Q HACERLO !!!!!!
        private Solution BestImprove(Solution bestSol)
        {
            // bool improved = false;
            // RandomManager impRandom = new RandomManager();

            return bestSol;
        }

        private Solution FirstImprove(Solution bestSol)
        {
            bool improved = false;

            do
            {
                improved = false;

                Solution improvedSol = bestSol.Clone();
                List<int> candidateElements = new List<int>();
                for (int i = 0; i < _instance.GetElementCount(); i++)
                {
                    if (!improvedSol.ContainsElement(i))
                        candidateElements.Add(i);
                }

                // Remove a random element
                int elementToRemove = bestSol.GetElements().ElementAt(RandomManager.Next(bestSol.GetElementCount(), _randomType));

                // We remove the element from the solution and add it to the explored elements
                // If the element cannot be removed, we throw an exception
                if (!improvedSol.RemoveElement(elementToRemove))
                    throw new InvalidOperationException($"Error: Could not remove element {elementToRemove} from solution.");

                while (candidateElements.Count > 0)
                {
                    // We add a random element from the candidate list to the solution
                    int nextElement = candidateElements.ElementAt(RandomManager.Next(candidateElements.Count, _randomType));
                    candidateElements.Remove(nextElement);

                    if (improvedSol.AddElement(nextElement))
                    {

                        // If the new solution is better than the current best solution, we update the best solution and set improved to true
                        if (improvedSol.GetMaxInterrsection() > bestSol.GetMaxInterrsection())
                        {
                            bestSol = improvedSol.Clone();
                            improved = true;
                            break;
                        }
                    }
                }

            } while (improved);

            return bestSol;
        }

        private int CalculateNextElement(Solution s, HashSet<int> candidateList)
        {
            int element = -1;

            while (s.GetElementCount() < _instance.GetK() && candidateList.Count > 0)
            {
                float threshold = CalculateThreshold(s, candidateList, out int gMin);

                HashSet<int> restrictedCandidateList = new HashSet<int>();
                PriorityList<int> priorityList = new PriorityList<int>();
                float totalGreedyValue = 0f;

                // Suponiendo que gValue puede ser <= 0, desplazamos para que el mínimo sea al menos 1
                int offset = gMin <= 0 ? (1 - gMin) : 0;

                // Exponente: 0 cuando _alpha == 1 (uniforme), ~4 cuando _alpha == 0 (muy sesgado a lo mejor)
                double exponent = 4.0 * Math.Pow(1.0 - _alpha, 1.5);

                foreach (int i in candidateList)
                {
                    int gValue = GetGreedyValue(s, i);
                    if (gValue >= threshold)
                    {
                        float adjusted = Math.Max(1.0f, gValue + offset);
                        float greedyValue = (_alpha >= 0.999f) ? 1.0f : (float)Math.Pow(adjusted, exponent);

                        restrictedCandidateList.Add(i);
                        priorityList.Add(i, greedyValue);
                        totalGreedyValue += greedyValue;
                    }
                }

                if (totalGreedyValue == 0f)
                {
                    element = AddRandomElementToSolution(s, candidateList);

                    if (element == -1)
                        break;

                    continue;
                }

                element = CalculateNextRandomElement(s, candidateList, priorityList);
            }

            return element;
        }

        private float CalculateThreshold(Solution s, HashSet<int> candidateList, out int gMin)
        {
            gMin = int.MaxValue;
            int gMax = int.MinValue;
            long sumGreedy = 0;
            int count = 0;

            foreach (int i in candidateList)
            {
                int gValue = GetGreedyValue(s, i);
                gMin = Math.Min(gMin, gValue);
                gMax = Math.Max(gMax, gValue);
                sumGreedy += gValue;
                count++;
            }

            if (gMin == int.MaxValue || count == 0)
            {
                string info = $"\tCurrent file: {_instance.GetFileName()}\n" +
                    $"\tCurrent solution: {s.GetElements().Count()} elements\n" +
                    $"\tCandidate list: {candidateList.Count} elements\n" +
                    $"\tAlgorithm: {_algorithmName}\n" +
                    $"\tImprovement Type: {_improvementType}";

                throw new InvalidOperationException($"{info}\n" +
                    $"\n\tError: No candidates available to calculate threshold.");
            }

            float avgGreedy = (float)sumGreedy / count;

            // Con _alpha = 0 no partimos exactamente de gMax, sino de un punto algo más abierto
            // (mezcla entre gMax y la media) para que sigan pudiendo colarse peores candidatos.
            // Con _alpha = 1 bajamos hasta gMin (máxima apertura).
            float baseHigh = Math.Max(avgGreedy, gMax - 0.15f * (gMax - gMin));

            return baseHigh - _alpha * (baseHigh - gMin);
        }

        private int CalculateNextRandomElement(Solution s, HashSet<int> candidateList, PriorityList<int> priorityList)
        {
            if (priorityList.Count == 0)

            {
                throw new InvalidOperationException($"Error: No candidates available to select an element.");
            }

            int index = RandomManager.Next(priorityList.Count, _randomType);
            int element = priorityList.RemoveElementAt(index).ElementId;

            candidateList.Remove(element);
            s.AddElement(element);

            return element;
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
