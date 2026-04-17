using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.Predictions;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Infrastructure.PredictionModels;

namespace TFG.BackendTests.Unit.Infrastructure.PredictionModels
{
    public class SVDFunkPredictionModelTests
    {
        private static readonly IReadOnlyList<AudioInfo> Audios = AlgorithmTestHelpers.Audios();
        private static readonly IReadOnlyList<RoomInfo> Rooms = TestFactories.AllRooms();

        [Fact]
        public void Algorithm_ReturnsCorrectEnum()
            => Assert.Equal(PredictionAlgorithm.FunkSvd, new FunkSVDPredictionModel().Algorithm);

        [Fact]
        public void PredictRanking_EmptyTrainingSet_ReturnsNull()
        {
            var result = new FunkSVDPredictionModel().PredictRanking(
                Guid.NewGuid(), AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                Array.Empty<RankingEntry>(),
                Audios, Rooms);

            Assert.Null(result);
        }

        [Fact]
        public void PredictRanking_SufficientData_ReturnsValidPermutation()
        {
            var result = new FunkSVDPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(6),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        [Fact]
        public void PredictRanking_ConsistentData_TopAudioIsCorrect()
        {
            // 10 users all prefer audio 14 → model should predict it as rank 4
            var result = new FunkSVDPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(10),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.Equal(4, result![14]);
        }

        [Fact]
        public void PredictRanking_WarmUser_ReturnsValidPermutation()
        {
            var result = new FunkSVDPredictionModel().PredictRanking(
                AlgorithmTestHelpers.WarmUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(5),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        [Fact]
        public void PredictRanking_ReturnsExactlyFourItems()
        {
            var result = new FunkSVDPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(4),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.Equal(4, result!.Count);
        }

        [Fact]
        public void PredictRanking_DifferentResultsForDifferentPreferences()
        {
            // Users prefer audio 14; another set prefers audio 11
            var pref14 = AlgorithmTestHelpers.ConsistentTrainingData(5);
            var pref11 = new List<RankingEntry>();
            for (int u = 0; u < 5; u++)
            {
                var uid = new Guid($"{u + 10:D8}-0000-0000-0000-000000000000");
                pref11.Add(new RankingEntry(uid, 1, 11, 4));
                pref11.Add(new RankingEntry(uid, 1, 12, 3));
                pref11.Add(new RankingEntry(uid, 1, 13, 2));
                pref11.Add(new RankingEntry(uid, 1, 14, 1));
            }

            // Target user only in pref14 group
            var uid14 = new Guid("01000000-0000-0000-0000-000000000000");
            var uid11 = new Guid("10000000-0000-0000-0000-000000000000");

            var r14 = new FunkSVDPredictionModel().PredictRanking(
                new Guid("99000000-0000-0000-0000-000000000000"), 1,
                AlgorithmTestHelpers.AudioIds, pref14, Audios, Rooms);

            var r11 = new FunkSVDPredictionModel().PredictRanking(
                new Guid("99000000-0000-0000-0000-000000000001"), 1,
                AlgorithmTestHelpers.AudioIds, pref11, Audios, Rooms);

            // The models learned from opposite preferences — top-1 should differ
            // (audio 14 is best in pref14 data, audio 11 is best in pref11 data)
            Assert.NotEqual(r14![14], r11![14]);
        }
    }
}
