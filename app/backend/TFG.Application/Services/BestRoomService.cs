using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Logs;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;
using TFG.Domain.Services;

namespace TFG.Application.Services
{
    // Computes which acoustic room is most preferred by users, either globally
    // (optionally filtered by musical genre) or for a single survey.
    //
    // Data source: actual rankings from UserSurveyRanking (not predictions).
    // Eligible users are those who have ≥1 PredictionLog within the filters
    // (using Svd_k2 as a proxy, consistent with the other commands).
    public class BestRoomService
    {
        private readonly IPredictionLogRepository _logRepo;
        private readonly ISurveyRepository _surveyRepo;
        private readonly IUserSurveyRepository _userSurveyRepo;

        public BestRoomService(
            IPredictionLogRepository logRepo,
            ISurveyRepository surveyRepo,
            IUserSurveyRepository userSurveyRepo)
        {
            _logRepo = logRepo;
            _surveyRepo = surveyRepo;
            _userSurveyRepo = userSurveyRepo;
        }

        // Returns room preference statistics across all surveys, optionally
        // restricted to surveys whose musical genre matches the given musical genre name.
        public async Task<BestRoom> GenerateGlobalAsync(
            string? genreName,
            DateTime? before,
            int? maxUsers)
        {
            var allSurveys = (await _surveyRepo.GetAllAsync()).ToList();

            if (!string.IsNullOrEmpty(genreName))
            {
                allSurveys = allSurveys
                    .Where(s => s.MusicalGenre.MusicalGenreName
                        .Equals(genreName, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var surveyIds = allSurveys.Select(s => s.Id).ToHashSet();
            var eligibleUsers = await GetEligibleUsersAsync(before, maxUsers);

            var rankings = (await _userSurveyRepo.GetAllRankingsAsync())
                .Where(r => surveyIds.Contains(r.SurveyId)
                         && eligibleUsers.Contains(r.UserId))
                .ToList();

            var audioToRoom = allSurveys
                .SelectMany(s => s.Audios)
                .Where(a => a.Room != null)
                .GroupBy(a => a.Id)
                .ToDictionary(g => g.Key, g => g.First().Room!);

            var rooms = BuildRoomRows(rankings, audioToRoom);

            string label = string.IsNullOrEmpty(genreName) ? "ALL genres" : genreName;

            return new BestRoom
            {
                Label = label,
                GeneratedAt = DateTime.UtcNow,
                Before = before,
                MaxUsers = maxUsers,
                ActualUsers = eligibleUsers.Count,
                SurveysIncluded = allSurveys.Count,
                Rooms = rooms
            };
        }

        // Returns room preference statistics for one specific survey.
        // Eligible users are restricted to those who answered that survey.
        public async Task<BestRoom?> GenerateSurveyAsync(
            int surveyId,
            DateTime? before,
            int? maxUsers)
        {
            var survey = await _surveyRepo.GetByIdAsync(surveyId);
            if (survey == null) return null;

            var eligibleUsers = await GetEligibleUsersForSurveyAsync(surveyId, before, maxUsers);

            var rankings = (await _userSurveyRepo.GetAllRankingsAsync())
                .Where(r => r.SurveyId == surveyId
                         && eligibleUsers.Contains(r.UserId))
                .ToList();

            var audioToRoom = survey.Audios
                .Where(a => a.Room != null)
                .GroupBy(a => a.Id)
                .ToDictionary(g => g.Key, g => g.First().Room!);

            var rooms = BuildRoomRows(rankings, audioToRoom);

            string label = $"{survey.TitleEs} ({survey.MusicalGenre.MusicalGenreName})";

            return new BestRoom
            {
                Label = label,
                GeneratedAt = DateTime.UtcNow,
                Before = before,
                MaxUsers = maxUsers,
                ActualUsers = eligibleUsers.Count,
                SurveysIncluded = 1,
                Rooms = rooms
            };
        }

        // ── Shared helpers ────────────────────────────────────────────────────

        private static List<RoomRankRow> BuildRoomRows(
            IEnumerable<TFG.Domain.Entities.Surveys.UserSurveyRanking> rankings,
            Dictionary<int, TFG.Domain.Entities.Surveys.Room> audioToRoom)
        {
            return rankings
                .Where(r => audioToRoom.ContainsKey(r.AudioId))
                .GroupBy(r => audioToRoom[r.AudioId].Id)
                .Select(g =>
                {
                    var room = audioToRoom[g.First().AudioId];
                    int votes = g.Count();

                    // convert domain (1=best) → model (4=best)
                    var convertedRanks = g
                        .Select(r => PredictionMetricsService.ConvertDomainRankToModelRank(r.Position))
                        .ToList();

                    return new RoomRankRow(
                        RoomName: room.Name,
                        TRmid: room.TRmid,
                        Gmid: room.Gmid,
                        LF: room.LF,
                        AvgRank: convertedRanks.Average(),
                        Votes: votes,
                        Top1Pct: convertedRanks.Count(r => r == 4) * 100.0 / votes);
                })
                .OrderByDescending(r => r.AvgRank)
                .ToList();
        }

        // Users with ≥1 log for any survey within the time window,
        // capped to maxUsers ordered by earliest log timestamp.
        private async Task<HashSet<Guid>> GetEligibleUsersAsync(
            DateTime? before, int? maxUsers)
        {
            var logs = (await _logRepo.GetLatestPerUserSurveyAsync(
                    PredictionAlgorithm.Svd_k2, before: null, maxUsers: null))
                .ToList();

            if (before.HasValue)
                logs = logs.Where(l => l.Timestamp < before.Value).ToList();

            return logs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp))
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToHashSet();
        }

        // Users who answered a specific survey within the time window,
        // capped to maxUsers ordered by earliest log timestamp.
        private async Task<HashSet<Guid>> GetEligibleUsersForSurveyAsync(
            int surveyId, DateTime? before, int? maxUsers)
        {
            var logs = (await _logRepo.GetBySurveyAndAlgorithmAsync(
                    surveyId, PredictionAlgorithm.Svd_k2, before: null, maxUsers: null))
                .ToList();

            if (before.HasValue)
                logs = logs.Where(l => l.Timestamp < before.Value).ToList();

            return logs
                .GroupBy(l => l.UserId)
                .OrderBy(g => g.Min(l => l.Timestamp))
                .Select(g => g.Key)
                .Take(maxUsers ?? int.MaxValue)
                .ToHashSet();
        }
    }
}
