using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaxInterventionK_Subsets
{
    internal class ExperimentResult
    {
        public string AlgorithmName { get; set; }
        public string _ImprovementType { get; set; }
        public float Alpha { get; set; }
        public float Beta { get; set; }
        public int Iterations { get; set; }
        public int MaxIntersection { get; set; }
        public double TimeMs { get; set; }
        public int RandomSeed { get; set; }

        public ExperimentResult(
            string algorithmName,
            ImprovementType improvementType,
            float alpha,
            float beta,
            int iterations,
            int maxIntersection,
            double timeMs,
            int randomSeed)
        {
            AlgorithmName = algorithmName;
            _ImprovementType = improvementType.ToString();
            Alpha = alpha;
            Beta = beta;
            Iterations = iterations;
            MaxIntersection = maxIntersection;
            TimeMs = timeMs;
            RandomSeed = randomSeed;
        }

        public ExperimentResult(
            string algorithmName,
            ImprovementType improvementType,
            float alpha,
            int iterations,
            int maxIntersection,
            double timeMs,
            int randomSeed) : this(algorithmName, improvementType, alpha, -1, iterations, maxIntersection, timeMs, randomSeed) { }

        public ExperimentResult(
            string algorithmName,
            float alpha,
            int iterations,
            int maxIntersection,
            double timeMs,
            int randomSeed) : this(algorithmName, ImprovementType.None, alpha, -1, iterations, maxIntersection, timeMs, randomSeed) { }

        /// <summary>
        /// Saves the result of the experiments in a csv format
        /// </summary>
        /// <param name="filePath">The file path to save the results</param>
        public void SaveResultCSV(string filePath)
        {

            string instanceFolderCSV = Path.GetFullPath(
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..")
                );
            instanceFolderCSV = Path.Combine(instanceFolderCSV, "results");

            string resultsFolderCSV = Path.Combine(instanceFolderCSV, "IndividualResults");

            string resultFileName = Path.GetFileNameWithoutExtension(filePath) + ".csv";
            string resultFilePath = Path.Combine(resultsFolderCSV, resultFileName);

            Directory.CreateDirectory(resultsFolderCSV);

            bool fileExists = File.Exists(resultFilePath);

            StreamWriter streamWriter = new StreamWriter(
                resultFilePath,
                append: true,
                encoding: Encoding.UTF8);

            if (!fileExists)
            {
                streamWriter.WriteLine(
                    "AlgorithmName;" +
                    "ImprovementType;" +
                    "Alpha;" +
                    "Beta;" +
                    "Iterations;" +
                    "MaxIntersection;" +
                    "TimeMs;" +
                    "RandomSeed");
            }

            streamWriter.WriteLine(
                $"{AlgorithmName};" +
                $"{_ImprovementType};" +
                $"{Alpha.ToString(CultureInfo.InvariantCulture)};" +
                $"{Beta.ToString(CultureInfo.InvariantCulture)};" +
                $"{Iterations};" +
                $"{MaxIntersection};" +
                $"{TimeMs.ToString(CultureInfo.InvariantCulture)};" +
                $"{RandomSeed}");

            streamWriter.Close();
        }
    }
}
