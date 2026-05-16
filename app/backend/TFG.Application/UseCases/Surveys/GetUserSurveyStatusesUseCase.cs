using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Application.DTOs;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.Predictions;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;
using TFG.Domain.Services;

namespace TFG.Application.UseCases.Surveys
{
    // Returns surveys ordered to maximise information gain for all prediction models
    //
    // Ordering pipeline:
    //  1. Group surveys by the scoring formula (highest score first).
    //  2. Append completed surveys or those in progress that were completed before at the very bottom.
    //
    // Scoring formula within each sub-group:
    //
    //   score(u, e) =
    //       0.45 * model_disagreement(u, e)   ← main driver 
    //     + 0.35 * coverage_deficit(e)             ← avoid over-sampling (NOT normalized since values are already in the [0,1] range)
    //     + 0.10 * information_gain_potential(e)   ← cross-user ranking variance
    //     + 0.10 * validation_bonus(u, e)          ← occasionally re-validate
    //
    // ── Model disagreement
    //
    //   Measures how much the three representative models disagree on the
    //   predicted ranking for THIS USER on THIS SURVEY:
    //
    //     disagreement = avg( kendall_distance(pred_A, pred_B) )
    //                    over the three pairs {svd_k2 ↔ funk, svd_k2 ↔ ranknet,
    //                                          funk ↔ ranknet}
    //
    //   where kendall_distance(A,B) = (1 - kendall_tau(A,B)) / 2 ∈ [0, 1].
    //   A value of 1 means the two rankings are exactly opposite; 0 means identical.
    //   Returns 1.0 (max uncertainty) when fewer than 2 models produce a prediction.
    public class GetUserSurveyStatusesUseCase : IGetUserSurveyStatusesUseCase
    {

        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPredictionLogRepository _predictionLogRepository;
        private readonly IEnumerable<IPredictionModel> _models;

        public GetUserSurveyStatusesUseCase(
            IUserSurveyRepository userSurveyRepository, 
            ISurveyRepository surveyRepository, 
            IUserRepository userRepository,
            IPredictionLogRepository predictionLogRepository,
            IEnumerable<IPredictionModel> models)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
            _predictionLogRepository = predictionLogRepository;
            _models = models;
        }

        public async Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId)
        {
            var userSurveys = await _userSurveyRepository.GetAllByUserIdAsync(userId);

            var surveys = await _surveyRepository.GetAllAsync();

            var user = await _userRepository.GetByIdAsync(userId)
                         ?? throw UserHttpExceptionMessages.NotFound();
        
            var userSurveysDict = userSurveys.ToDictionary(us => us.SurveyId);

            var allSurveys = (await _surveyRepository.GetAllAsync()).ToList();

            // Compute survey scores 
            var scores = await ComputeSurveyScores(userId, allSurveys);

            var surveysWithExistingRankings = userSurveys
              .Where(us => us.Rankings.Any())
              .Select(us => us.SurveyId)
              .ToHashSet();

            // Build DTOs with ordering
            var dtos = allSurveys
                .Select(s =>
                {
                    userSurveysDict.TryGetValue(s.Id, out var us);
                    var status = us?.Status ?? SurveyStatus.NotCompleted;
                    bool isCompleted = status == SurveyStatus.Completed;
                    bool isInProgress = status == SurveyStatus.InProgress;

                    // A survey is "previously completed" if:
                    //   (a) its status is Completed, or
                    //   (b) it is InProgress but already has rankings
                    bool previouslyCompleted =
                        status == SurveyStatus.Completed ||
                        surveysWithExistingRankings.Contains(s.Id);

                    return new SurveyOrderingEntry(
                        SurveyId: s.Id,
                        TitleEs: s.TitleEs,
                        TitleEn: s.TitleEn,
                        TitleVa: s.TitleVa,
                        StatusString: MapStatus(status),
                        PreviouslyCompleted: previouslyCompleted,
                        IsCompleted: isCompleted,
                        IsInProgress: isInProgress,
                        Score: scores.GetValueOrDefault(s.Id, 1.0)
                    );
                })
                .OrderBy(e => e.PreviouslyCompleted ? 1 : 0)   // completed → bottom
                .ThenByDescending(e => e.Score)        // then by formula score
                .ThenBy(e => e.SurveyId)
                .Select(e => new UserSurveyStatusDTO
                {
                    SurveyId = e.SurveyId,
                    TitleEs = e.TitleEs,
                    TitleEn = e.TitleEn,
                    TitleVa = e.TitleVa,
                    Status = e.StatusString
                })
                .ToList();

            return new GetUserSurveyStatusesResponse { UserSurveyStatuses = dtos };


        }

        // Scoring formula 

        private async Task<Dictionary<int, double>> ComputeSurveyScores(
            Guid userId, List<Survey> allSurveys)
        {
            // ── Shared data needed for PredictRanking calls ───────────────────

            // All rankings across all users, in model format (rank 4 = most preferred).
            // We apply leave-one-out per survey inside ComputeModelDisagreement.
            var allRankingsDomain = (await _userSurveyRepository.GetAllRankingsAsync()).ToList();
            var allRankingsModel = allRankingsDomain
                .Select(r => new RankingEntry(
                    r.UserId, r.SurveyId, r.AudioId,
                    PredictionMetricsService.ConvertDomainRankToModelRank(r.Position)))
                .ToList();

            var allSurveyEntities = await _surveyRepository.GetAllAsync();
            var allSurveyList = allSurveyEntities.ToList();

            var audios = allSurveyList
                .SelectMany(s => s.Audios, (s, a) =>
                    new AudioInfo(a.Id, a.SurveyId, a.RoomId, s.MusicalGenreId))
                .DistinctBy(a => a.AudioId)
                .ToList();

            var rooms = allSurveyList
                .SelectMany(s => s.Audios)
                .Where(a => a.Room != null)
                .Select(a => new RoomInfo(
                    a.Room!.Id,
                    (double)a.Room.TRmid,
                    (double)a.Room.Gmid,
                    (double)a.Room.LF))
                .DistinctBy(r => r.RoomId)
                .ToList();

            // Three representative models (one per algorithmic family)
            var representativeModels = _models
                .Where(m => DisagreementAlgorithms.Contains(m.Algorithm))
                .ToList();

            // Gather all latest prediction logs per survey
            // (one per user per survey per algorithm)
            // excludeFistSurveyPerUser = true → avoid cold-start noise from users first-ever survey
            var logsBySurvey = new Dictionary<int, List<SurveyLogSummary>>();
            foreach (var s in allSurveys)
            {
                var logs = (await _predictionLogRepository
                    .GetLatestPerUserForSurveyAsync(s.Id, excludeFirstSurveyPerUser: true))
                    .ToList();
                logsBySurvey[s.Id] = BuildSummaries(logs);
            }

            // Gather all latest prediction logs per survey
            // (one per user per survey per algorithm)
            // excludeFistSurveyPerUser = false → include all logs for information gain 
            var logsBySurveyForCoverageDeficit = new Dictionary<int, List<SurveyLogSummary>>();
            foreach (var s in allSurveys)
            {
                var logs = (await _predictionLogRepository
                    .GetLatestPerUserForSurveyAsync(s.Id, excludeFirstSurveyPerUser: false))
                    .ToList();
                logsBySurveyForCoverageDeficit[s.Id] = BuildSummaries(logs);
            }

            // ── Component 1: Model disagreement for this user ──────────────
            // Variance of predicted rank (position 1-4) across algorithms,
            // averaged over the 4 audios.  High variance = uncertain.
            var disagreement = new Dictionary<int, double>();
            foreach (var s in allSurveys)
            {
                disagreement[s.Id] = await ComputeModelDisagreementAsync(
                    userId, s, allRankingsModel, audios, rooms, representativeModels);
            }

            // ── Component 2: Coverage deficit ─────────────────────────────
            // 1 / (distinct users who completed this survey + 1)
            var rawCoverage = allSurveys.ToDictionary(
                s => s.Id,
                s => logsBySurveyForCoverageDeficit[s.Id].Select(l => l.UserId).Distinct().Count());

            int maxCount = rawCoverage.Values.DefaultIfEmpty(0).Max();
            var coverageDeficit = allSurveys.ToDictionary(
                s => s.Id,
                s => maxCount == 0
                    ? 1.0
                    : 1.0 - (double)rawCoverage[s.Id] / (maxCount + 1));

            // ── Component 3: Information gain potential ────────────────────
            // Standard deviation of actual rankings across users for this survey.
            // High = users disagree = valuable survey to sample.
            var infoGain = allSurveys.ToDictionary(
                s => s.Id,
                s => ComputeInformationGain(logsBySurvey[s.Id]));

            // Normalise all components to [0,1] except coverageDeficit
            NormaliseDict(disagreement);
            NormaliseDict(infoGain);

            // ── Component 4: Validation bonus ─────────────────────────────
            // When algorithms are confident (low avg MAE), occasionally validate.
            // Uses a deterministic hash per (userId, surveyId) → no flickering.
            var validation = allSurveys.ToDictionary(
                s => s.Id,
                s => ComputeValidationBonus(userId, s.Id, logsBySurvey[s.Id]));

            // DEBUG LOGS
            foreach (var s in allSurveys)
            {
                Console.WriteLine(
                    $"Survey {s.Id} | " +
                    $"dis={disagreement[s.Id]} | " +
                    $"cov={coverageDeficit[s.Id]} | " +
                    $"info={infoGain[s.Id]} | " +
                    $"val={validation[s.Id]}"
                );
            }


            // ── Combine ────────────────────────────────────────────────────
            return allSurveys.ToDictionary(
                s => s.Id,
                s => 0.45 * disagreement[s.Id]
                     + 0.35 * coverageDeficit[s.Id]
                     + 0.10 * infoGain[s.Id]
                     + 0.10 * validation[s.Id]);
        }

        private static readonly HashSet<PredictionAlgorithm> DisagreementAlgorithms = new()
        {
            PredictionAlgorithm.Svd_k2,   
            PredictionAlgorithm.FunkSvd,   
            PredictionAlgorithm.RankNet    
        };


        // ── Component helpers ────────────────────────────────────────────────


        //  Computes model disagreement by calling PredictRanking on each of the
        //  three representative models, applying leave-one-out for the target survey.
        //
        //  Leave-one-out: the training data excludes rankings where
        //  userId == targetUserId AND surveyId == targetSurvey.Id.
        //  This gives the prediction the model would have produced had the user
        //  not yet completed that survey.
        private static async Task<double> ComputeModelDisagreementAsync(
            Guid targetUserId,
            Survey targetSurvey,
            IReadOnlyList<RankingEntry> allRankingsModel,
            IReadOnlyList<AudioInfo> audios,
            IReadOnlyList<RoomInfo> rooms,
            IReadOnlyList<IPredictionModel> models)
        {
            // Leave-one-out training set for this (user, survey) pair
            var trainingRankings = allRankingsModel
                .Where(r => !(r.UserId == targetUserId && r.SurveyId == targetSurvey.Id))
                .ToList();

            var surveyAudioIds = targetSurvey.Audios.Select(a => a.Id).ToList();

            // Collect a ranking prediction from each model
            var predictions = new List<Dictionary<int, int>>();
            foreach (var model in models)
            {
                var pred = model.PredictRanking(
                    targetUserId,
                    targetSurvey.Id,
                    surveyAudioIds,
                    trainingRankings,
                    audios,
                    rooms);

                if (pred != null)
                    predictions.Add(pred);
            }

            if (predictions.Count < 2) return 1.0; // max uncertainty

            // Average Kendall distance over all C(n,2) pairs
            double totalDist = 0;
            int pairs = 0;

            for (int i = 0; i < predictions.Count - 1; i++)
                for (int j = i + 1; j < predictions.Count; j++)
                {
                    double tau = ComputeKendallTau(predictions[i], predictions[j]);
                    double dist = (1.0 - tau) / 2.0;   // [−1,1] → [0,1]
                    totalDist += dist;
                    pairs++;
                }

            return pairs == 0 ? 1.0 : totalDist / pairs;
        }

        // Kendall τ between two audioId→rank dictionaries.
        // Returns 0.0 when the rankings share fewer than 2 common audio IDs.
        private static double ComputeKendallTau(
            Dictionary<int, int> a, Dictionary<int, int> b)
        {
            var ids = a.Keys.Intersect(b.Keys).ToList();
            int n = ids.Count;
            if (n < 2) return 0.0;

            int concordant = 0, discordant = 0;

            for (int i = 0; i < n - 1; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int signA = Math.Sign(a[ids[i]] - a[ids[j]]);
                    int signB = Math.Sign(b[ids[i]] - b[ids[j]]);

                    if (signA == 0 || signB == 0) continue;
                    if (signA == signB) concordant++;
                    else discordant++;
                }

            int total = concordant + discordant;
            return total == 0 ? 0.0 : (double)(concordant - discordant) / total;
        }

        private static double ComputeInformationGain(List<SurveyLogSummary> logs)
        {
            // Use actual rankings of all users for this survey
            var actualRankings = logs
                .GroupBy(l => l.UserId)
                .Select(g => g.OrderByDescending(l => l.Timestamp).First())
                .Select(l => DeserializeRanking(l.ActualRankingJson))
                .Where(d => d != null)
                .ToList();

            if (actualRankings.Count < 2) return 1.0; // no data → max gain

            var audioIds = actualRankings[0]!.Keys.ToList();
            double totalStd = 0;
            foreach (var aid in audioIds)
            {
                var ranks = actualRankings.Select(d => (double)d![aid]).ToList();
                double mean = ranks.Average();
                double std = Math.Sqrt(ranks.Average(r => (r - mean) * (r - mean)));
                totalStd += std;
            }

            // Max std for uniform distribution over 1–4 ≈ 1.12
            return Math.Min(totalStd / audioIds.Count / 1.12, 1.0);
        }

        private static double ComputeValidationBonus(
            Guid userId, int surveyId, List<SurveyLogSummary> logs)
        {
            // Deterministic 15% sampling using (userId, surveyId) hash
            int hash = HashCode.Combine(userId, surveyId);
            bool selected = Math.Abs(hash) % 100 < 15;

            return selected ? 1.0 : 0.0;
        }

        private static void NormaliseDict(Dictionary<int, double> d)
        {
            double min = d.Values.DefaultIfEmpty(0).Min();
            double max = d.Values.DefaultIfEmpty(1).Max();
            if (max - min < 1e-10) return;
            foreach (var key in d.Keys.ToList())
                d[key] = (d[key] - min) / (max - min);
        }

        // ── Serialisation helpers ────────────────────────────────────────────

        private static List<SurveyLogSummary> BuildSummaries(
            IEnumerable<PredictionLog> logs)
        {
            return logs.Select(l => new SurveyLogSummary(
                l.UserId, l.Algorithm,
                l.PredictedRanking, l.ActualRanking,
                l.Mae, l.Timestamp)).ToList();
        }

        private static Dictionary<int, int>? DeserializeRanking(string json)
        {
            try
            {
                return JsonSerializer
                    .Deserialize<Dictionary<string, int>>(json)
                    ?.ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value);
            }
            catch { return null; }
        }


        private static string MapStatus(SurveyStatus status)
        {
            return status switch
            {
                SurveyStatus.NotCompleted => "not-completed",
                SurveyStatus.InProgress => "in-progress",
                SurveyStatus.Completed => "completed",
                _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
            };
        }

        // ── Private types ────────────────────────────────────────────────────

        private record SurveyOrderingEntry(
            int SurveyId, string TitleEs, string TitleEn,string TitleVa,string StatusString, bool PreviouslyCompleted,
            bool IsCompleted, bool IsInProgress, double Score);

        private record SurveyLogSummary(
            Guid UserId, PredictionAlgorithm Algorithm,
            string PredictedRankingJson, string ActualRankingJson,
            double Mae, DateTime Timestamp);
    }
}

