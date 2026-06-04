using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using TFG.Application.Services;
using TFG.Domain.Entities.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TFG.Application.DTOs.Logs;
using System.Diagnostics;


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
    //         --exclude-first-survey → Omits each user's first-ever completed survey.
    //                                  Cold-start predictions (colMean / itemBias) on
    //                                  the first survey artificially lower MAE; this
    //                                  flag removes that bias from the snapshot.
    //
    // 2. survey-stats
    //    - Generates detailed statistics for a specific survey.
    //    - Only includes users who answered that survey.
    //    - Optional filters:
    //         --algorithm   → specific algorithm (otherwise all)
    //         --max-users   → limits to first N users who answered the survey
    //         --before      → only logs before a given date
    //         --exclude-first-survey → Omits each user's first-ever completed survey.
    //                                  Cold-start predictions (colMean / itemBias) on
    //                                  the first survey artificially lower MAE; this
    //                                  flag removes that bias from the snapshot.
    //
    // 3. generate-svd
    //    - Reconstructs the global rating matrix R (actual + SVD k=2 predictions).
    //    - Options: --max-users N, --before "DD/MM/YY HH:mm"
    //
    // 4. best-room
    //    - Most preferred rooms across all surveys (or filtered by genre).
    //    - Options: --genre <name>, --max-users N, --before "DD/MM/YY HH:mm"
    //
    // 5. best-room-survey
    //    - Most preferred rooms for a single survey.
    //    - Options: --survey-id N (required), --max-users N, --before "DD/MM/YY HH:mm"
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
            try
            {
                using var scope = host.Services.CreateScope();
                var services = scope.ServiceProvider;

                string command = GetArg(args, "--command") ?? "";
                string? algoStr = GetArg(args, "--algorithm");
 
                int? maxUsers = ParseInt(GetArg(args, "--max-users"));
                int? surveyId = ParseInt(GetArg(args, "--survey-id"));
                string? genreStr = GetArg(args, "--genre");
                DateTime? before = ParseDate(GetArg(args, "--before"));
                bool excludeFirst = HasFlag(args, "--exclude-first-survey");

                var algorithms = ResolveAlgorithms(algoStr).ToList(); 
                
                switch (command.ToLower())
                {
                    case "snapshot":
                        foreach (var algo in algorithms)
                            await RunSnapshot(services, algo, before, maxUsers, excludeFirst);
                        break;

                    case "survey-stats":
                        if (surveyId == null)
                        {
                            Console.Error.WriteLine("--survey-id required");
                            return;
                        }

                        foreach (var algo in algorithms)
                            await RunSurveyStats(services, algo, surveyId.Value, before, maxUsers, excludeFirst);
                        break;

                    case "generate-svd":
                        await RunGenerateSvdMatrix(services, before, maxUsers);
                        break;

                    case "best-room":
                        await RunBestRoom(services, genreStr, before, maxUsers);
                        break;

                    case "best-room-survey":
                        if (surveyId == null)
                        {
                            Console.Error.WriteLine("--survey-id is required for best-room-survey");
                            return;
                        }
                        await RunBestRoomSurvey(services, surveyId.Value, before, maxUsers);
                        break;

                    default:
                        Console.WriteLine($"Unknown command: {command}");
                        break;
                     
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR: {ex.Message}");
                Console.WriteLine(ex.StackTrace);

                throw;
            }
        }
       
        private static async Task RunSnapshot(
            IServiceProvider services,
            PredictionAlgorithm algorithm,
            DateTime? before,
            int? maxUsers,
            bool excludeFirst)
        {
            var svc = services.GetRequiredService<ModelSnapshotService>();

            var snapshot = await svc.GenerateAsync(
                algorithm, before, maxUsers,excludeFirst);

            PrintSnapshot(snapshot);
        }

        private static async Task RunSurveyStats(
            IServiceProvider services,
            PredictionAlgorithm algorithm,
            int surveyId,
            DateTime? before,
            int? maxUsers,
            bool excludeFirst)
        {
            var svc = services.GetRequiredService<SurveyStatsService>();

            var stats = await svc.GenerateAsync(
                algorithm, surveyId, before, maxUsers,excludeFirst);

            PrintSurveyStats(stats);
        }

        private static async Task RunGenerateSvdMatrix(
            IServiceProvider services,
            DateTime? before,
            int? maxUsers)
        {
            var svc = services.GetRequiredService<SvdMatrixService>();
            var result = await svc.GenerateAsync(before, maxUsers);
            PrintSvdMatrix(result);
        }

        private static async Task RunBestRoom(
            IServiceProvider services,
            string? genreStr,
            DateTime? before,
            int? maxUsers)
        {
            var svc = services.GetRequiredService<BestRoomService>();
            var result = await svc.GenerateGlobalAsync(genreStr, before, maxUsers);
            PrintBestRoom(result);
        }

        private static async Task RunBestRoomSurvey(
            IServiceProvider services,
            int surveyId,
            DateTime? before,
            int? maxUsers)
        {
            var svc = services.GetRequiredService<BestRoomService>();
            var result = await svc.GenerateSurveyAsync(surveyId, before, maxUsers);

            if (result == null)
            { 
                Console.Error.WriteLine($"Survey {surveyId} not found."); return; 
            }

            PrintBestRoom(result);
        }

        // ── Helpers ─────────────────────────

        private static string? GetArg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        //Returns true when parameter appears as a standalone flag (no value).
        private static bool HasFlag(string[] args, string flag)
            => args.Contains(flag, StringComparer.OrdinalIgnoreCase);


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

        private static IReadOnlyList<PredictionAlgorithm> ResolveAlgorithms(string? algoStr)
        {
            if (string.IsNullOrEmpty(algoStr))
                return Enum.GetValues(typeof(PredictionAlgorithm))
                    .Cast<PredictionAlgorithm>()
                    .ToList();

            var normalized = algoStr.Replace("-", "_");

            if (Enum.TryParse<PredictionAlgorithm>(normalized, true, out var algo))
                return new[] { algo };

            throw new Exception($"Unknown algorithm: {algoStr}");
        }

        // ── Print ─────────────────────────
        private static void PrintSnapshot(dynamic s)
        {
            Console.WriteLine($"\n═══ MODEL SNAPSHOT ─ {s.Algorithm} ───");
            Console.WriteLine($"Generated at    : {s.GeneratedAt:dd/MM/yy HH:mm} UTC");
            Console.WriteLine($"Users           : {s.NumUsers}");
            Console.WriteLine($"Ratings         : {s.NumRatings}");
            Console.WriteLine($"Global MAE      : {s.GlobalMae:F4}  (variance = {s.GlobalMaeVariance:F4})");
            Console.WriteLine($"Spearman avg    : {s.SpearmanAvg:F4}");
            Console.WriteLine($"Kendall τ avg   : {s.KendallAvg:F4}");
            Console.WriteLine($"Top-1 accuracy  : {s.Top1Accuracy:P1}");

            if (s.AvgDeltaMae != null)
                Console.WriteLine($"Avg Delta MAE   : {s.AvgDeltaMae:F4} (negative = improvement)");
            Console.WriteLine();

            if (s.PerSurvey.Count > 0)
            {
                Console.WriteLine("Per survey breakdown:");
                Console.WriteLine($"{"Survey",-25} {"Responses",8} {"MAE",10} {"MAE variance",12} {"Spearman avg",12} {"Kendall τ avg",12} {"Top-1 accuracy",14} {"Avg Delta MAE",12} {"Last update",17}");
                Console.WriteLine(new string('─', 132));
                foreach (var ps in s.PerSurvey)
                {
                    string improvement = ps.AvgImprovement != null ? ps.AvgImprovement.ToString("F4") : "—";
                    string surveyTitle = ps.SurveyTitle;
                    if (surveyTitle.Length > 25)
                        surveyTitle = surveyTitle.Substring(0, 22) + "...";

                    Console.WriteLine(
                        $"{surveyTitle,-25} {ps.Responses,8} {ps.Mae,10:F3} {ps.MaeVariance,12:F3} " +
                        $"{ps.Spearman,12:F3} {ps.KendallTau,12:F3} {ps.Top1Accuracy,14:P0} {improvement,12} " +
                        $"{ps.LastUpdated:dd/MM/yy HH:mm}");
                }
                Console.WriteLine();
            }
        }

        private static void PrintSurveyStats(dynamic s)
        {
            Console.WriteLine($"\n═══ SURVEY STATS ─ {s.SurveyTitle} (id={s.SurveyId}) ─ {s.Algorithm} ───");
            Console.WriteLine($"Generated at    : {s.GeneratedAt:dd/MM/yy HH:mm} UTC");
            Console.WriteLine($"Last log        : {s.LastUpdated:dd/MM/yy HH:mm} UTC");
            Console.WriteLine($"Users           : {s.TimesAnswered}");
            Console.WriteLine($"MAE             : {s.AvgMae:F4}  (variance = {s.VarianceMae:F4})");
            Console.WriteLine($"Spearman avg    : {s.AvgSpearman:F4}");
            Console.WriteLine($"Kendall τ avg   : {s.AvgKendallTau:F4}");
            Console.WriteLine($"Top-1 accuracy  : {s.Top1Accuracy:P1}");

            if (s.AvgImprovement != null)
                Console.WriteLine($"Avg Delta MAE   : {s.AvgImprovement:F4} (negative = improvement)");
            Console.WriteLine();
        }

        private static void PrintSvdMatrix(SvdMatrix r)
        {
            const int colW = 16;
            Console.WriteLine("\n═══ SVD RATING MATRIX ──────────────────────────────");
            Console.WriteLine($"Generated : {r.GeneratedAt:dd/MM/yy HH:mm} UTC");
            Console.WriteLine($"Before    : {r.Before?.ToString("dd/MM/yy HH:mm") ?? "no limit"}");
            Console.WriteLine($"Max users : {r.MaxUsers?.ToString() ?? "no limit"}  (actual: {r.Rows.Count})");
            Console.WriteLine($"Surveys   : {r.SurveyTitles.Count}");
            Console.WriteLine($"*         : SVD k=2 predicted (user did not answer that survey)");
            Console.WriteLine();

            // Header
            Console.Write("user_id".PadRight(38));
            foreach (var title in r.SurveyTitles)
            Console.Write(title.Truncate(colW - 2).PadRight(colW));
            Console.WriteLine();
            Console.WriteLine(new string('─', 38 + r.SurveyTitles.Count * colW));

            // Rows
            foreach (var row in r.Rows)
            {
                Console.Write(row.UserId.ToString().PadRight(38));
                foreach (var cell in row.Cells)
                    Console.Write(cell.PadRight(colW));
                Console.WriteLine();
            }
            Console.WriteLine();
        }

        private static void PrintBestRoom(BestRoom r)
        {
            Console.WriteLine($"\n═══ BEST ROOM ─ {r.Label} ────────────────────────");
            Console.WriteLine($"Generated : {r.GeneratedAt:dd/MM/yy HH:mm} UTC");
            Console.WriteLine($"Before    : {r.Before?.ToString("dd/MM/yy HH:mm") ?? "no limit"}");
            Console.WriteLine($"Max users : {r.MaxUsers?.ToString() ?? "no limit"}  (actual: {r.ActualUsers})");
            Console.WriteLine($"Surveys   : {r.SurveysIncluded}");
            Console.WriteLine();
            Console.WriteLine(
                $"{"#",-4} {"Room",-12} {"AvgRank",9} {"Top1%",7} {"Votes",7}  {"TRmid",7} {"Gmid",7} {"LF",6}");
            Console.WriteLine(new string('─', 68));

            int pos = 1;
            foreach (var room in r.Rooms)
            {
                Console.WriteLine(
                    $"{pos,-4} {room.RoomName,-12} {room.AvgRank,9:F3} {room.Top1Pct,7:F1} {room.Votes,7}  " +
                    $"{room.TRmid,7:F2} {room.Gmid,7:F2} {room.LF,6:F2}");
                pos++;
            }

            Console.WriteLine();
            Console.WriteLine("AvgRank : average position (1=least preferred, 4=most preferred)");
            Console.WriteLine("Top1%   : % of users who ranked this room as their favourite");
            Console.WriteLine();
        }


    }

    internal static class StringExtensions
    {
        public static string Truncate(this string s, int max)
            => s.Length <= max ? s : s[..max];
    }

}
