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
    public class SVDPredictionModelTests
    {
        private static readonly IReadOnlyList<AudioInfo> Audios = AlgorithmTestHelpers.Audios();
        private static readonly IReadOnlyList<RoomInfo> Rooms = TestFactories.AllRooms();

        // ── Null guard ────────────────────────────────────────────────────────

        [Theory]
        [InlineData(1)]
        [InlineData(null)]  // null = full SVD
        public void PredictRanking_EmptyTrainingSet_ReturnsNull(int? k)
        {
            var model = new SvdPredictionModel(k);
            var result = model.PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                Array.Empty<RankingEntry>(),
                Audios, Rooms);

            Assert.Null(result);
        }

        // ── Valid ranking structure ───────────────────────────────────────────

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(null)]
        public void PredictRanking_SufficientData_ReturnsValidPermutation(int? k)
        {
            var model = new SvdPredictionModel(k);
            var training = AlgorithmTestHelpers.ConsistentTrainingData();

            var result = model.PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                training, Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        // ── Warm user (already in training set) ───────────────────────────────

        [Theory]
        [InlineData(2)]
        [InlineData(null)]
        public void PredictRanking_WarmUser_ReturnsValidPermutation(int? k)
        {
            var model = new SvdPredictionModel(k);
            var training = AlgorithmTestHelpers.ConsistentTrainingData();

            var result = model.PredictRanking(
                AlgorithmTestHelpers.WarmUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                training, Audios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }

        // ── Consistency with clear preference signal ──────────────────────────

        [Fact]
        public void PredictRanking_ConsistentData_TopAudioIsCorrect()
        {
            // 10 users all prefer audio 14 (room 4) the most
            var model = new SvdPredictionModel(2);
            var training = AlgorithmTestHelpers.ConsistentTrainingData(10);

            var result = model.PredictRanking(
                AlgorithmTestHelpers.ColdStartUserId,
                AlgorithmTestHelpers.SurveyId,
                AlgorithmTestHelpers.AudioIds,
                training, Audios, Rooms);

            Assert.NotNull(result);
            Assert.Equal(4, result![14]); // audio 14 should get rank 4 (most preferred)
        }

        // ── Algorithm identifier ──────────────────────────────────────────────

        [Theory]
        [InlineData(1, PredictionAlgorithm.Svd_k1)]
        [InlineData(2, PredictionAlgorithm.Svd_k2)]
        [InlineData(3, PredictionAlgorithm.Svd_k3)]
        [InlineData(4, PredictionAlgorithm.Svd_k4)]
        [InlineData(5, PredictionAlgorithm.Svd_k5)]
        [InlineData(null, PredictionAlgorithm.Svd_kFull)]
        public void Algorithm_Property_ReturnsCorrectEnum(int? k, PredictionAlgorithm expected)
        {
            Assert.Equal(expected, new SvdPredictionModel(k).Algorithm);
        }

        // ── Invalid k ─────────────────────────────────────────────────────────

        [Fact]
        public void Constructor_KLessThanOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SvdPredictionModel(0));
        }

        // ── Fold-in produces result for cold-start user with known data ────────

        [Fact]
        public void PredictRanking_ColdStartUserWithOtherSurveyData_ReturnsResult()
        {
            // Cold-start user has completed survey 2 but not survey 1
            var coldUserId = AlgorithmTestHelpers.ColdStartUserId;
            var training = AlgorithmTestHelpers.ConsistentTrainingData(5);

            // Add cold-start user's data for a different survey
            training.Add(new RankingEntry(coldUserId, 2, 21, 4));
            training.Add(new RankingEntry(coldUserId, 2, 22, 3));
            training.Add(new RankingEntry(coldUserId, 2, 23, 2));
            training.Add(new RankingEntry(coldUserId, 2, 24, 1));

            var allAudios = new List<AudioInfo>(Audios)
            {
                new AudioInfo(21, 2, 1, 1),
                new AudioInfo(22, 2, 2, 1),
                new AudioInfo(23, 2, 3,1),
                new AudioInfo(24, 2, 4,1),
            };

            var result = new SvdPredictionModel(2).PredictRanking(
                coldUserId, 1,
                AlgorithmTestHelpers.AudioIds,
                training, allAudios, Rooms);

            Assert.NotNull(result);
            Assert.True(TestFactories.IsValidRanking(result!));
        }
    }
}
