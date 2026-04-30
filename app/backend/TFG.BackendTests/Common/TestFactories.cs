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
    // Shared factories and helpers used across most test files.
    public static class TestFactories
    {
        // Rooms 
        public static readonly RoomInfo RoomDry = new(1, 0.35, -2.0, 0.01);   // Teatro
        public static readonly RoomInfo RoomMid = new(2, 1.19, 8.5, 0.24);   // Parainfo
        public static readonly RoomInfo RoomWet = new(3, 1.87, 6.0, 0.18);   // Torrent
        public static readonly RoomInfo RoomWet2 = new(4, 3.08, 13.5, 0.18); // Lonja

        // Standard user IDs for tests
        public static readonly Guid[] StandardUserIds = new[]
        {
            new Guid("11000000-0000-0000-0000-000000000000"),
            new Guid("22000000-0000-0000-0000-000000000000"),
            new Guid("33000000-0000-0000-0000-000000000000"),
            new Guid("44000000-0000-0000-0000-000000000000")
        };

        public static IReadOnlyList<RoomInfo> AllRooms()
            => new[] { RoomDry, RoomMid, RoomWet, RoomWet2 };

        public static List<Room> CreateRoomsFromInfo()
        {
            return AllRooms()
                .Select(r => new Room(r.RoomId, GetRoomName(r.RoomId),(decimal) r.TRmid, (decimal) r.Gmid, (decimal) r.LF))
                .ToList();
        }

        private static string GetRoomName(int id) => id switch
        {
            1 => "Teatro",
            2 => "Parainfo",
            3 => "Torrent",
            4 => "Lonja",
            _ => $"Room{id}"
        };

        // Audios
        // 4 audios per survey, one per room
        public static IReadOnlyList<AudioInfo> AudiosForSurvey(int surveyId)
            => new[]
            {
                new AudioInfo(surveyId * 10 + 1, surveyId, 1,1),
                new AudioInfo(surveyId * 10 + 2, surveyId, 2,1),
                new AudioInfo(surveyId * 10 + 3, surveyId, 3,1),
                new AudioInfo(surveyId * 10 + 4, surveyId, 4,1),
            };

        public static int GetAudioIdForRoom(int surveyId, int roomId)
           => surveyId * 10 + roomId;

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
        public static List<RankingEntry> CreateConsistentRankings(
            int surveyId, int[] audioPrefs, Guid[] userIds = null)
        {
            // Use standard user IDs if none provided
            if(userIds == null) { userIds = StandardUserIds; }

            var rankings = new List<RankingEntry>();

            // From roomIds to audioIds
            var audioIds = audioPrefs
                .Select(roomId => GetAudioIdForRoom(surveyId, roomId))
                .ToArray();

            for (int u = 0; u < userIds.Length; u++)
            {
                var userId = userIds[u];
                for (int i = 0; i < audioIds.Length; i++)
                {
                    // First in the array = most preferred → highest rank
                    int rank = audioIds.Length - i;
                    rankings.Add(new RankingEntry(userId, surveyId, audioIds[i], rank));
                }
            }
            return rankings;
        }

        public static List<RankingEntry> CreateStandardConsistentRankings(int surveyId, Guid[]? userIds = null)
        {
            return CreateConsistentRankings(surveyId, new[] { 4, 3, 2, 1 }, userIds);
        }

        // Builds rankings for multiple surveys where the preference order is
        // always Room4 > Room3 > Room2 > Room1 (descending room ID = more preferred).
        public static List<RankingEntry> CreateMultiSurveyConsistentRankings(
            int[] surveyIds, Guid[]? userIds = null)
        {
            var rankings = new List<RankingEntry>();
            foreach (var sid in surveyIds)
            {
                rankings.AddRange(CreateStandardConsistentRankings(sid, userIds));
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

            var log = new PredictionLog(
                userId, surveyId, algorithm,
                Serialize(predicted), Serialize(actual),
                mae, spearman, kendallTau, top1, deltaMae);

            log.SetTimestamp(timestamp ?? DateTime.Now);
            

            return log;
        }

        public static string Serialize(Dictionary<int, int> ranking)
            => JsonSerializer.Serialize(
                   ranking.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));

        // ── Domain entities ───────────────────────────────────────────────────

        public static Survey MakeSurvey(int id, string title = "Test Survey", int genreId = 1, string genreName = "Genre1")
        {
            var genre = new MusicalGenre(genreId, genreName, genreName, genreName); // create musical genre
            var survey = new Survey(id, title, title,title, genreId);
            survey.SetMusicalGenre(genre); 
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

        public static List<UserSurveyRanking> ToUserSurveyRankings(this IEnumerable<RankingEntry> entries)
        {
            return entries
                .Select(e => new UserSurveyRanking(e.UserId, e.SurveyId, e.AudioId, e.Rank))
                .ToList();
        }
    }
}

