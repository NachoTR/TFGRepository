using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using TFG.Application.Services;
using TFG.Domain.Entities.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;


namespace TFG.Infrastructure.Commands
{
    // Entry point for executing console-based commands.
    //
    // This runner is triggered when the application is launched with the "--command"
    // argument. It allows offline analysis of prediction performance without requiring
    // HTTP endpoints.
    //
    // Supported commands:
    // 
    // 1. snapshot
    //    - Generates a ModelSnapshot for one or all algorithms.
    //    - Includes aggregated metrics across all surveys.
    //    - Optional filters:
    //         --algorithm   → specific algorithm (otherwise all)
    //         --max-users   → limits to first N users who completed ≥1 survey
    //         --before      → only logs before a given date (local time, converted to UTC)
    //
    // 2. survey-stats
    //    - Generates detailed statistics for a specific survey.
    //    - Only includes users who answered that survey.
    //    - Optional filters:
    //         --algorithm   → specific algorithm (otherwise all)
    //         --max-users   → limits to first N users who answered the survey
    //         --before      → only logs before a given date
    //
    // Date handling:
    // - Input dates use European format: "dd/MM/yy HH:mm"
    // - They are interpreted as local time and converted to UTC,
    //   matching how PredictionLog.Timestamp is stored.
    //
    // Notes:
    // - Users are always selected based on actual activity (PredictionLog),
    //   meaning only users who completed surveys are considered.
    // - No seed/test users are included.
    public static class ConsoleCommandRunner
    {
        public static async Task RunAsync(string[] args, IHost host)
        {
            using var scope = host.Services.CreateScope();
            var services = scope.ServiceProvider;

            string command = GetArg(args, "--command") ?? "";
            string? algoStr = GetArg(args, "--algorithm");

            int? maxUsers = ParseInt(GetArg(args, "--max-users"));
            int? surveyId = ParseInt(GetArg(args, "--survey-id"));
            DateTime? before = ParseDate(GetArg(args, "--before"));

            var algorithms = ResolveAlgorithms(algoStr);

            switch (command.ToLower())
            {
                case "snapshot":
                    foreach (var algo in algorithms)
                        await RunSnapshot(services, algo, before, maxUsers);
                    break;

                case "survey-stats":
                    if (surveyId == null)
                    {
                        Console.WriteLine("--survey-id required");
                        return;
                    }

                    foreach (var algo in algorithms)
                        await RunSurveyStats(services, algo, surveyId.Value, before, maxUsers);
                    break;

                default:
                    Console.WriteLine($"Unknown command: {command}");
                    break;
            }
        }

        private static async Task RunSnapshot(
            IServiceProvider services,
            PredictionAlgorithm algorithm,
            DateTime? before,
            int? maxUsers)
        {
            var svc = services.GetRequiredService<ModelSnapshotService>();

            var snapshot = await svc.GenerateAsync(
                algorithm, before, maxUsers);

            PrintSnapshot(snapshot);
        }

        private static async Task RunSurveyStats(
            IServiceProvider services,
            PredictionAlgorithm algorithm,
            int surveyId,
            DateTime? before,
            int? maxUsers)
        {
            var svc = services.GetRequiredService<SurveyStatsService>();

            var stats = await svc.GenerateAsync(
                algorithm, surveyId, before, maxUsers);

            PrintSurveyStats(stats);
        }

        // ── Helpers ─────────────────────────

        private static string? GetArg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private static int? ParseInt(string? s)
            => s != null ? int.Parse(s) : null;

        private static DateTime? ParseDate(string? s)
        {
            if (s == null) return null;

            var local = DateTime.ParseExact(
                s,
                "dd/MM/yy HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal);

            return local.ToUniversalTime();
        }

        private static IEnumerable<PredictionAlgorithm> ResolveAlgorithms(string? algoStr)
        {
            if (string.IsNullOrEmpty(algoStr))
                return Enum.GetValues(typeof(PredictionAlgorithm))
                    .Cast<PredictionAlgorithm>();

            if (Enum.TryParse<PredictionAlgorithm>(
                algoStr.Replace("-", ""),
                true,
                out var algo))
                return new[] { algo };

            throw new Exception($"Unknown algorithm: {algoStr}");
        }

        // ── Print ─────────────────────────

        private static void PrintSnapshot(dynamic s)
        {
            Console.WriteLine($"\n═══ MODEL SNAPSHOT ─ {s.Algorithm} ───");
            Console.WriteLine($"Users: {s.NumUsers} | Ratings: {s.NumRatings}");
            Console.WriteLine($"MAE: {s.GlobalMae:F4} | Spearman: {s.SpearmanAvg:F4}");
            Console.WriteLine($"Top1: {s.Top1Accuracy:P1}");

            foreach (var ps in s.PerSurvey)
            {
                Console.WriteLine(
                    $"{ps.SurveyTitle} → MAE={ps.Mae:F3} | Top1={ps.Top1Accuracy:P0}");
            }
        }

        private static void PrintSurveyStats(dynamic s)
        {
            Console.WriteLine($"\n═══ SURVEY {s.SurveyTitle} ─ {s.Algorithm} ───");
            Console.WriteLine($"Users: {s.TimesAnswered}");
            Console.WriteLine($"MAE: {s.AvgMae:F4} | Var: {s.VarianceMae:F4}");
            Console.WriteLine($"Top1: {s.Top1Accuracy:P1}");
        }
    }

}
