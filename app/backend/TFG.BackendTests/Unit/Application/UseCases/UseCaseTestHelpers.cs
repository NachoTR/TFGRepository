using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Services;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Surveys;
using System.Text.Json;

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class UseCaseTestHelpers
    {
        public static readonly int[] AudioIds = { 2, 3, 4, 5 };

        public const string BaseUrl = "http://localhost:5000";

        public static void ConfigureStaticFiles()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["App:BaseUrl"] = BaseUrl
                })
                .Build();
            StaticFileUrlService.Configure(config);
        }

        // Builds a Survey with 4 Audio entities attached, each linked to a different room.
        // Audio IDs = 2..5.
        public static Survey SurveyWithAudios(int surveyId, string title = "S", int genreId = 4)
        {
            var survey = TestFactories.MakeSurvey(surveyId, title, genreId, "Flamenco");

            var rooms = TestFactories.CreateRoomsFromInfo();

            var audios = Enumerable.Range(1, 4)
                .Select(i => {
                    var audio = new Audio(1 + i, surveyId,
                                       $"path/{surveyId}-{i}.mp3", roomId: i);
                    audio.SetSurvey(survey);
                    audio.SetRoom(rooms[i - 1]);
                    return audio;

                }).ToList();
        
            SetNavigation(survey, audios);
            return survey;
        }

        private static void SetNavigation(Survey survey, List<Audio> audios)
        {
            var prop = typeof(Survey).GetProperty("Audios", BindingFlags.Public | BindingFlags.Instance);
            if (prop?.CanWrite == true) { prop.SetValue(survey, audios); return; }

            var field = typeof(Survey).GetField("_Audios", BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null) { field.SetValue(survey, audios); return; }

            var col = prop?.GetValue(survey) as ICollection<Audio>;
            if (col != null) foreach (var a in audios) col.Add(a);
        }

        public static PredictionLog MakeLog(
            Guid userId, int surveyId,
            PredictionAlgorithm algo = PredictionAlgorithm.Svd_k2,
            double mae = 0.5,
            Dictionary<int, int>? predicted = null,
            DateTime? timestamp = null)
        {
            return TestFactories.MakeLog(userId, surveyId, algo, mae,
                spearman: 0.8, kendallTau: 0.67, top1: true,
                deltaMae: null, timestamp: timestamp);
        }

        // Creates a PredictionLog with a custom predicted ranking.
        // Since TestFactories.MakeLog uses a fixed predicted ranking,
        // we need this helper for tests that require specific predictions.
        public static PredictionLog MakeLogWithPredicted(
            Guid userId, int surveyId,
            PredictionAlgorithm algo,
            Dictionary<int, int> predicted,
            double mae = 0.5,
            DateTime? timestamp = null)
        {
            static string Ser(Dictionary<int, int> d) =>
                JsonSerializer.Serialize(d.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));

            var actual = new Dictionary<int, int> { { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 1 } };

            var log = new PredictionLog(userId, surveyId, algo, Ser(predicted), Ser(actual),
                mae, 0.8, 0.67, true, null);
            if (timestamp.HasValue) log.SetTimestamp(timestamp.Value);
            return log;
        }

        public static User MakeUserWithGenres(Guid id, params (int Id, string Name)[] genres)
        {
            var user = TestFactories.MakeUser(id);
            user.AddMultipleGenres(genres.Select(g => new MusicalGenre(g.Id, g.Name, g.Name,g.Name)));
            return user;
        }

        public static UserSurvey StartedSurvey(Guid userId, int surveyId = 1)
        {
            var us = new UserSurvey(userId, surveyId);
            us.Start(AudioIds.ToList());

            us.Progress.SetStartedAt(DateTime.UtcNow.AddSeconds(-16));

            return us;
        }

        public static UserSurvey CompletedSurvey(Guid userId, int surveyId = 1)
        {
            var us = new UserSurvey(userId, surveyId);
            us.Start(AudioIds.ToList());

            // Simulate choices until completion
            while (!us.RecordChoice(false)) { }

            return us;
        }
    }
}
