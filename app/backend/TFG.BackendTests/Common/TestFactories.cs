using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.Predictions;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Entities.Enums;
using System.Text.Json;

namespace TFG.BackendTests.Common
{
    // Shared factories and helpers used across all test files.
    public static class TestFactories
    {
        // Rooms 
        public static readonly RoomInfo RoomDry = new(1, 0.35, -2.0, 0.01);   // Teatro
        public static readonly RoomInfo RoomMid = new(2, 1.19, 8.5, 0.24);   // Parainfo
        public static readonly RoomInfo RoomWet = new(3, 1.87, 6.0, 0.18);   // Torrent
        public static readonly RoomInfo RoomWet2 = new(4, 3.08, 13.5, 0.18); // Lonja

        public static IReadOnlyList<RoomInfo> AllRooms()
            => new[] { RoomDry, RoomMid, RoomWet, RoomWet2 };

        // Audios
        // 4 audios per survey, one per room
        public static IReadOnlyList<AudioInfo> AudiosForSurvey(int surveyId)
            => new[]
            {
                new AudioInfo(surveyId * 10 + 1, surveyId, 1),
                new AudioInfo(surveyId * 10 + 2, surveyId, 2),
                new AudioInfo(surveyId * 10 + 3, surveyId, 3),
                new AudioInfo(surveyId * 10 + 4, surveyId, 4),
            };

        // Combined for multiple surveys
        public static IReadOnlyList<AudioInfo> AudiosForSurveys(params int[] surveyIds)
        {
            var list = new List<AudioInfo>();
            foreach (var s in surveyIds) list.AddRange(AudiosForSurvey(s));
            return list;
        }

        // ── Rankings ──────────────────────────────────────────────────────────

        // Creates users each giving the same
        // preference order (audioPrefs[0] = most preferred → rank 4).
        public static List<RankingEntry> ConsistentRankings(
            int surveyId, int[] audioIds, int[] audioPrefs, int numUsers = 4)
        {
            // audioPrefs is ordered most-preferred first → rank 4 downto 1
            var rankings = new List<RankingEntry>();
            for (int u = 0; u < numUsers; u++)
            {
                var userId = new Guid($"{u:D8}-0000-0000-0000-000000000000");
                for (int i = 0; i < audioIds.Length; i++)
                {
                    int rank = audioIds.Length - i; // first in audioPrefs → rank 4
                    rankings.Add(new RankingEntry(userId, surveyId, audioPrefs[i], rank));
                }
            }
            return rankings;
        }

        // Builds rankings for multiple surveys where the preference order is
        // always Room4 > Room3 > Room2 > Room1 (descending room ID = more preferred).
        public static List<RankingEntry> MultiSurveyConsistentRankings(
            int[] surveyIds, int numUsers = 4)
        {
            var rankings = new List<RankingEntry>();
            foreach (var sid in surveyIds)
            {
                var audios = AudiosForSurvey(sid);
                // Prefer higher room ID
                var ordered = new[] { audios[3].AudioId, audios[2].AudioId, audios[1].AudioId, audios[0].AudioId };
                rankings.AddRange(ConsistentRankings(sid, ordered, ordered, numUsers));
            }
            return rankings;
        }

        // ── PredictionLog helpers ─────────────────────────────────────────────

        public static PredictionLog MakeLog(
            Guid userId, int surveyId,
            PredictionAlgorithm algorithm,
            double mae = 0.5,
            double spearman = 0.8,
            double kendallTau = 0.67,
            bool top1 = true,
            double? deltaMae = null,
            DateTime? timestamp = null)
        {
            var predicted = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };
            var actual = new Dictionary<int, int> { { 1, 4 }, { 2, 3 }, { 3, 2 }, { 4, 1 } };

            return new PredictionLog(
                userId, surveyId, algorithm,
                Serialize(predicted), Serialize(actual),
                mae, spearman, kendallTau, top1, deltaMae);
        }

        public static string Serialize(Dictionary<int, int> ranking)
            => JsonSerializer.Serialize(
                   ranking.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));

        // ── Domain entities ───────────────────────────────────────────────────

        public static Survey MakeSurvey(int id, string title = "Test Survey", int genreId = 1)
        {
            var survey = new Survey(id, title, genreId);
            return survey;
        }

        public static User MakeUser(Guid? id = null)
            => new User(id ?? Guid.NewGuid(), PreferredLanguage.Es);

        // Verifies that the ranking is a valid permutation of {1,2,3,4}.
        public static bool IsValidRanking(Dictionary<int, int> ranking)
        {
            if (ranking == null || ranking.Count != 4) return false;
            var values = ranking.Values.OrderBy(v => v).ToList();
            return values.SequenceEqual(new[] { 1, 2, 3, 4 });
        }
    }
}
