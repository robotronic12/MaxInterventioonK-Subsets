using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MaxInterventionK_Subsets
{
    internal class Program
    {
        private const int NUM_SEEDS = 1;

        // false => una instancia detrás de otra: tiempos limpios, sin competencia entre hilos.
        // Los resultados de calidad son idénticos con true y con false.
        private const bool RUN_PARALLEL = true;

        private static void Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Stopwatch totalTime = Stopwatch.StartNew();

            string targetPath;
            bool shouldCleanResults = false;

            // Procesar argumentos
            if (args.Length == 0)
            {
                string solutionDir = Path.GetFullPath(
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..")
                );

                string resultsDir = Path.Combine(solutionDir, "instances");

                Console.WriteLine($"Taken default folder: {resultsDir}");
                targetPath = resultsDir;

                Console.WriteLine($"Taken default config: cleaning old files");
                shouldCleanResults = true;
            }
            else
            {
                targetPath = args[0];

                // Verificar si hay argumento para limpiar resultados
                if (args.Length > 1 && (args[1] == "--clean" || args[1] == "-c"))
                {
                    shouldCleanResults = true;
                }
            }

            string[] instanceFiles;

            if (File.Exists(targetPath))
            {
                // Caso 1: La ruta es un único archivo
                if (!targetPath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("The specified file is not a .txt file.");
                    return;
                }
                instanceFiles = new string[] { targetPath };
            }
            else if (Directory.Exists(targetPath))
            {
                // Caso 2: La ruta es una carpeta (busca en ella y en todas sus subcarpetas)
                instanceFiles = Directory.GetFiles(targetPath, "*.txt", SearchOption.AllDirectories);
                Array.Sort(instanceFiles);

                if (instanceFiles.Length == 0)
                {
                    Console.WriteLine("The folder and its subfolders do not contain any .txt files.");
                    return;
                }
            }
            else
            {
                Console.WriteLine("The specified file or folder does not exist: " + targetPath);
                return;
            }

            // Limpiar resultados antiguos si se especificó el argumento
            if (shouldCleanResults)
            {
                CleanOldResults();
            }

            ParallelOptions options = new ParallelOptions
            {
                MaxDegreeOfParallelism = RUN_PARALLEL ? Environment.ProcessorCount : 1
            };

            for (int i = 0; i < NUM_SEEDS; i++)
            {
                Console.WriteLine($"Base seed: {RandomManager.BaseSeed}");

                Parallel.ForEach(instanceFiles, options, instanceFile =>
                {
                    try
                    {
                        ExecuteInstance(instanceFile);
                    }
                    catch (Exception exception)
                    {
                        Console.WriteLine($"Fatal error in instance {Path.GetFileName(instanceFile)}: {exception.Message}");
                    }
                });

                // Siguiente ronda: solo desde el hilo principal, cuando ya no hay hilos trabajando
                RandomManager.BaseSeed += 50;
            }

            Console.WriteLine("All instances have finished.");

            totalTime.Stop();
            Console.WriteLine($"Finish time: {totalTime.Elapsed}");
        }

        private static void ExecuteInstance(string filePath)
        {
            string instanceName = Path.GetFileName(filePath);

            Queue<string> crashReports = new Queue<string>();
            List<IAlgorithm> algorithms = new List<IAlgorithm>();
            Instance instance = new Instance(filePath);

            // Los constructores de GRASP con alpha = -1 sortean alpha: sembramos antes de crearlos
            RandomManager.SeedFor(instanceName);

            // Experiment 0
            algorithms.Add(new Greedy(instance));
            algorithms.Add(new RandomAlgorithm(instance, 1000));

            // Experiment 1
            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.GRASP));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.GRASP));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.GRASP));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.GRASP));

            // Experiment 2
            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.BiasedGRASP));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.BiasedGRASP));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.BiasedGRASP));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.BiasedGRASP));

            // Experiment 3
            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.GRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.GRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.GRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.GRASP, ImprovementType.FirstImprovement));

            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.GRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.GRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.GRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.GRASP, ImprovementType.BestImprovement));

            // Experiment 4
            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.BiasedGRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.BiasedGRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.BiasedGRASP, ImprovementType.FirstImprovement));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.BiasedGRASP, ImprovementType.FirstImprovement));

            algorithms.Add(new GRASP(instance, 0.25f, 10, GraspType.BiasedGRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, 0.5f, 10, GraspType.BiasedGRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, 0.75f, 10, GraspType.BiasedGRASP, ImprovementType.BestImprovement));
            algorithms.Add(new GRASP(instance, -1f, 10, GraspType.BiasedGRASP, ImprovementType.BestImprovement));

            // Experiment 5
            List<GraspType> graspTypes = new List<GraspType> { GraspType.IteratedGreedy, GraspType.BiasedGRASP };
            // IG con reinicio por iteración (tu diseño original, 10 iteraciones)
            foreach (float b in new[] { 0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f })
                algorithms.Add(new GRASP(instance, 0.25f, b, 10, graspTypes, ImprovementType.BestImprovement));

            // Ablación de aceptación (solo mejora)
            // algorithms.Add(new GRASP(instance, 0.25f, 0.4f, 10, graspTypes, ImprovementType.BestImprovement, false));

            // IG puro como referencia (una construcción y 10 ciclos): es el que acabas de ejecutar
            // algorithms.Add(new GRASP(instance, 0.25f, 0.5f, 10, graspTypes, ImprovementType.BestImprovement, true, false));

            // ToList(): se recorre una copia, así podemos quitar de 'algorithms' los que fallen
            foreach (IAlgorithm algorithm in algorithms.ToList())
            {
                try
                {
                    // Misma semilla para todos los algoritmos de la misma instancia:
                    // la comparación entre ellos es pareada y no depende de los hilos ni del orden.
                    RandomManager.SeedFor(instanceName);

                    Stopwatch stopwatch = Stopwatch.StartNew();
                    Solution solution = algorithm.Run();
                    stopwatch.Stop();

                    // Toda solución válida tiene exactamente K elementos (aunque su intersección sea 0)
                    if (solution == null || solution.GetElementCount() != instance.GetK())
                    {
                        int found = solution == null ? 0 : solution.GetElementCount();
                        throw new InvalidOperationException(
                            $"Invalid solution size: {found} elements, expected K = {instance.GetK()}");
                    }

                    algorithm.PrintSummarySolution();
                    algorithm.SetTimeElapsed(stopwatch.ElapsedMilliseconds);
                }
                catch (Exception exception)
                {
                    algorithms.Remove(algorithm);

                    string error = $"Error processing instance: {instanceName}, Exception Message:\n {exception.Message}\n";
                    Console.WriteLine(error);
                    crashReports.Enqueue(error);
                }
            }

            Console.WriteLine($"Finished processing instance succesfully: {instanceName}");
            SaveResults(filePath, crashReports, algorithms);
        }

        private static void CleanOldResults()
        {
            string path = Path.GetFullPath(
                    Path.Combine(AppContext.BaseDirectory, "..", "..", "..")
                );
            path = Path.Combine(path, "results", "IndividualResults");

            try
            {
                Console.WriteLine("Cleaning old result files...");

                // Buscar archivos CSV (tablas de resultados) en la carpeta y subcarpetas
                string[] csvFiles = Directory.GetFiles(path, "*.csv", SearchOption.AllDirectories);
                foreach (string csvFile in csvFiles)
                {
                    File.Delete(csvFile);
                    Console.WriteLine($"Deleted: {csvFile}");
                }

                // Buscar archivos de log de errores
                string[] errorLogFiles = Directory.GetFiles(path, "ErrorLog_*.txt", SearchOption.AllDirectories);
                foreach (string logFile in errorLogFiles)
                {
                    File.Delete(logFile);
                    Console.WriteLine($"Deleted: {logFile}");
                }

                Console.WriteLine("Old result files cleaned successfully.");
            }
            catch (Exception exception)
            {
                Console.WriteLine($"Error cleaning old results: {exception.Message}");
            }
        }

        private static void SaveResults(string path, Queue<string> crashReports, List<IAlgorithm> algorithms)
        {
            // Table saves
            foreach (IAlgorithm algorithm in algorithms)
            {
                algorithm.SaveExperimentResults(path);
            }

            // Error logs saves
            if (crashReports.Count > 0)
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string logFilePath = Path.Combine(path, $"ErrorLog_{timestamp}.txt");

                using (StreamWriter writer = new StreamWriter(logFilePath))
                {
                    while (crashReports.Count > 0)
                    {
                        string error = crashReports.Dequeue();
                        writer.WriteLine(error);
                    }
                }
            }
        }
    }
}