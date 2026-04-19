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
    public class RankNetPredictionModelTests
    {
        private static readonly IReadOnlyList<AudioInfo> Audios = AlgorithmTestHelpers.Audios();
        private static readonly IReadOnlyList<RoomInfo> Rooms = TestFactories.AllRooms();

        [Fact]
        public void Algorithm_ReturnsCorrectEnum()
            => Assert.Equal(PredictionAlgorithm.RankNet, new RankNetPredictionModel().Algorithm);

        [Fact]
        public void PredictRanking_EmptyTrainingSet_ReturnsNull()
        {
            var result = new RankNetPredictionModel().PredictRanking(
                Guid.NewGuid(), AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                Array.Empty<RankingEntry>(),
                Audios, Rooms);

            Assert.Null(result);
        }

        [Fact]
        public void PredictRanking_NoPairsGenerated_WhenRoomDataMissing_ReturnsNull()
        {
            // Audios have no room ID → no features can be built → no pairs
            var audiosNoRoom = new[]
            {
                new AudioInfo(11, 1, null,1),
                new AudioInfo(12, 1, null,1),
                new AudioInfo(13, 1, null,1),
                new AudioInfo(14, 1, null,1),
            };

            var result = new RankNetPredictionModel().PredictRanking(
                Guid.NewGuid(), 1,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(3),
                audiosNoRoom, Rooms);

            Assert.Null(result);
        }

        [Fact]
        public void PredictRanking_SufficientData_ReturnsValidPermutation()
        {
            var result = new RankNetPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(6),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        [Fact]
        public void PredictRanking_ReturnsExactlyFourItems()
        {
            var result = new RankNetPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(4),
                Audios, Rooms);

            Assert.NotNull(result);
            Assert.Equal(4, result!.Count);
        }

        [Fact]
        public void PredictRanking_GenreFeaturesDontBreakDimension()
        {
            // Two surveys (each one having a different genre) in training data
            var training = new List<RankingEntry>(AlgorithmTestHelpers.ConsistentTrainingData(4));
            var surveyTwoAudios = new[]
            {
                new AudioInfo(21, 2, 1, 1), new AudioInfo(22, 2, 2,2),
                new AudioInfo(23, 2, 3,1), new AudioInfo(24, 2, 4,2),
            };
            for (int u = 0; u < 3; u++)
            {
                var uid = new Guid($"{u + 20:D8}-0000-0000-0000-000000000000");
                training.Add(new RankingEntry(uid, 2, 21, 1));
                training.Add(new RankingEntry(uid, 2, 22, 2));
                training.Add(new RankingEntry(uid, 2, 23, 3));
                training.Add(new RankingEntry(uid, 2, 24, 4));
            }

            var allAudios = new List<AudioInfo>(Audios).Concat(surveyTwoAudios).ToList();

            var result = new RankNetPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId, 1,
                AlgorithmTestHelpers.AudioIds,
                training, allAudios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        [Fact]
        public void PredictRanking_AcousticSignalLearned_WetRoomPreferredWhenConsistent()
        {
            // All training users prefer room 4 (Lonja: TRmid=3.08, highest wet)
            // → the model should learn to assign high score to the wettest room
            var result = new RankNetPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                AlgorithmTestHelpers.ConsistentTrainingData(10),
                Audios, Rooms);

            Assert.NotNull(result);
            // Audio 14 maps to room 4 (wettest) → should be ranked 4 or 3
            Assert.True(result![14] >= 3,
                $"Expected audio 14 (wettest room) to rank ≥ 3, but got {result[14]}");
        }

        [Fact]
        public void PredictRanking_TargetSurveyIsReferenceCategory_StillProducesResult()
        {
            // The last surveyId becomes the reference category; prediction for it should work
            var training = AlgorithmTestHelpers.ConsistentTrainingData(5);
            // surveyId = 1 is the only survey, so it becomes the reference category
            var result = new RankNetPredictionModel().PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId, 1,
                AlgorithmTestHelpers.AudioIds,
                training, Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }
    }
}
