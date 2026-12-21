using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MaxInterventionK_Subsets;

namespace MaxInterventionK_Subsets
{
    internal class RandomAlgorithm : AAlgorithm
    {
        private int _nIterations;
        private readonly int[] _ids;

        public RandomAlgorithm(Instance instance, int n)
        {
            _algorithmName = "Random";
            _instance = instance;
            _nIterations = n;

            _ids = Enumerable.Range(0, instance.GetElementCount()).ToArray();
            _bestSolution = new Solution(instance);
        }

        public override Solution Run()
        {
            for (int i = 0; i < _nIterations; i++)
            {
                Solution currentSolution = Construct(_instance);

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
            int seed = RandomManager.GetSeed();
            ExperimentResult result = new ExperimentResult(
                _algorithmName,
                ImprovementType.None,
                -1,
                _nIterations,
                _bestSolution.GetMaxInterrsection(),
                _bestSolution.GetElementCount(),
                _elapsedMilliseconds,
                seed);

            result.SaveResultCSV(path);
        }

        private Solution Construct(Instance instance)
        {
            int n = instance.GetElementCount();
            int k = Math.Min(instance.GetK(), n);
            Solution s = new Solution(instance);

            for (int i = 0; i < k; i++)
            {
                int j = RandomManager.Next(i, n);
                int tmp = _ids[i]; _ids[i] = _ids[j]; _ids[j] = tmp;
                s.AddElement(_ids[i]);
            }

            return s;
        }
    }
}
