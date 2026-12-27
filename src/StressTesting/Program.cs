namespace GrommetPlugin.StressTesting
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using GrommetPlugin.Model;
    using GrommetPlugin.Wrapper;
    using Microsoft.VisualBasic.Devices;

    /// <summary>
    /// Консольное приложение для нагрузочного тестирования плагина.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Коэффициент перевода байтов в гигабайты (1 / 1024^3).
        /// </summary>
        private const double BytesToGigabytes =
            1.0 / (1024.0 * 1024.0 * 1024.0);

        /// <summary>
        /// Целевая длительность нагрузочного тестирования, ч.
        /// </summary>
        private const double TargetDurationHours = 8.0;

        /// <summary>
        /// Флаг закрытия документа после построения каждой итерации.
        /// </summary>
        private const bool CloseDocumentAfterBuild = true;

        /// <summary>
        /// Имя выходного файла журнала измерений.
        /// </summary>
        private const string LogFileName = "stress_test_log.txt";

        /// <summary>
        /// Флаг запроса корректной остановки цикла пользователем.
        /// </summary>
        private static volatile bool _stopRequested;

        /// <summary>
        /// Запускает цикл нагрузочного тестирования и пишет журнал.
        /// </summary>
        private static void Main()
        {
            Console.CancelKeyPress += (sender, args) =>
            {
                args.Cancel = true;
                _stopRequested = true;
                Console.WriteLine(
                    "Получен сигнал остановки. Завершение после итерации...");
            };

            var builder = new GrommetBuilder();
            var parameters = CreateAverageParameters();
            var iterationWatch = new Stopwatch();
            var totalWatch = Stopwatch.StartNew();
            var computerInfo = new ComputerInfo();
            TimeSpan targetDuration =
                TimeSpan.FromHours(TargetDurationHours);

            string logPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                LogFileName);

            Console.WriteLine($"Журнал измерений: {logPath}");
            Console.WriteLine(
                $"Длительность: {TargetDurationHours:0.#} ч. " +
                "Для досрочной остановки нажмите Ctrl+C.");

            using (var cpuCounter = new PerformanceCounter(
                "Processor",
                "% Processor Time",
                "_Total"))
            using (var writer = new StreamWriter(logPath, false))
            {
                cpuCounter.NextValue();
                writer.WriteLine(
                    "Iteration\tElapsed\tElapsedMs\tUsedRamGb\tCpuPercent");
                writer.Flush();

                int count = 0;

                while (!_stopRequested
                    && totalWatch.Elapsed < targetDuration)
                {
                    try
                    {
                        iterationWatch.Restart();
                        builder.Build(parameters);
                        iterationWatch.Stop();

                        if (CloseDocumentAfterBuild)
                        {
                            builder.CloseActiveDocument();
                        }

                        ulong usedBytes = computerInfo.TotalPhysicalMemory
                            - computerInfo.AvailablePhysicalMemory;
                        double usedRamGb = usedBytes * BytesToGigabytes;
                        float cpuPercent = cpuCounter.NextValue();

                        string line = string.Format(
                            CultureInfo.InvariantCulture,
                            "{0}\t{1:hh\\:mm\\:ss\\.fff}\t{2}\t{3:F4}\t{4:F2}",
                            ++count,
                            iterationWatch.Elapsed,
                            iterationWatch.ElapsedMilliseconds,
                            usedRamGb,
                            cpuPercent);

                        writer.WriteLine(line);
                        writer.Flush();

                        if (count % 10 == 0 || count == 1)
                        {
                            Console.WriteLine(
                                $"#{count} | {iterationWatch.ElapsedMilliseconds} мс" +
                                $" | ОЗУ: {usedRamGb:F2} ГБ" +
                                $" | ЦП: {cpuPercent:F1}%" +
                                $" | Прошло: {totalWatch.Elapsed:hh\\:mm\\:ss}");
                        }
                    }
                    catch (Exception exception)
                    {
                        iterationWatch.Stop();
                        Console.WriteLine(
                            $"Сбой на итерации #{count + 1}: " +
                            $"{exception.Message}");
                        writer.WriteLine(
                            $"# ERROR at {count + 1}: {exception.Message}");
                        writer.Flush();
                        break;
                    }
                }
            }

            Console.WriteLine(
                $"Тестирование завершено за {totalWatch.Elapsed:hh\\:mm\\:ss}.");
        }

        /// <summary>
        /// Формирует набор средних параметров модели для нагрузочного теста.
        /// </summary>
        /// <returns>Валидный экземпляр <see cref="GrommetParameters"/>.</returns>
        private static GrommetParameters CreateAverageParameters()
        {
            return new GrommetParameters
            {
                FlangeDiameter = 75.0,
                SeatDiameter = 65.0,
                CableHoleDiameter = 35.0,
                TotalHeight = 23.0,
                FlangeThickness = 3.0,
                Type = GrommetType.SwivelCover,
                SectorAngle = 90.0,
                IsFilletEnabled = true,
                FlangeFilletRadius = 1.0
            };
        }
    }
}
