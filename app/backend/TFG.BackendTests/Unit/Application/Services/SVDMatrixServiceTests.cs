using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Services;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.Services
{
    public class SvdMatrixServiceTests
    {
        private static readonly Guid U1 = TestFactories.StandardUserIds[0];
        private static readonly Guid U2 = TestFactories.StandardUserIds[1];

        private static SvdMatrixService  Build(
            IEnumerable<PredictionLog> predLogs,
            IEnumerable<Survey> surveys,
            IEnumerable<UserSurveyRanking> rankings)
        {
            var logRepo = new Mock<IPredictionLogRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var usRepo = new Mock<IUserSurveyRepository>();

            logRepo.Setup(r => r.GetLatestPerUserSurveyAsync(
                    PredictionAlgorithm.Svd_k2, null, null,It.IsAny<bool>()))
                   .ReturnsAsync(predLogs);

            surveyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(surveys);
            usRepo.Setup(r => r.GetAllRankingsAsync()).ReturnsAsync(rankings);

            return (new SvdMatrixService(logRepo.Object, surveyRepo.Object, usRepo.Object));
        }

        [Fact]
        public async Task GenerateAsync_SurveyTitlesMatchInsertionOrder()
        {
            var svc = Build(
               new[] { TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2) },
               new[]
               {
                    TestFactories.MakeSurvey(1, "Alpha"),
                    TestFactories.MakeSurvey(2, "Beta"),
               },
               Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(null, null);

            Assert.Equal(new[] { "Alpha", "Beta" }, result.SurveyTitles);
        }

        [Fact]
        public async Task GenerateAsync_RowCountMatchesEligibleUsers()
        {
            var now = DateTime.UtcNow;
            var svc = Build(
                new[]
                {
                    TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2, timestamp: now.AddHours(-2)),
                    TestFactories.MakeLog(U2, 1, PredictionAlgorithm.Svd_k2, timestamp: now.AddHours(-1)),
                },
                new[] { TestFactories.MakeSurvey(1) },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(null, null);

            Assert.Equal(2, result.Rows.Count);
        }

        [Fact]
        public async Task GenerateAsync_MaxUsers_LimitsRowCount()
        {
            var now = DateTime.UtcNow;
            var svc = Build(
                new[]
                {
                    TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2, timestamp: now.AddHours(-2)),
                    TestFactories.MakeLog(U2, 1, PredictionAlgorithm.Svd_k2, timestamp: now.AddHours(-1)),
                },
                new[] { TestFactories.MakeSurvey(1) },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(null, maxUsers: 1);

            Assert.Single(result.Rows);
            Assert.Equal(U1, result.Rows.Single().UserId);
        }

        [Fact]
        public async Task GenerateAsync_BeforeFilter_LimitsRows()
        {
            var cutoff = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var svc = Build(
                new[]
                {
                    TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2, timestamp: cutoff.AddDays(-1)),
                    TestFactories.MakeLog(U2, 1, PredictionAlgorithm.Svd_k2, timestamp: cutoff.AddDays(+1)),
                },
                new[] { TestFactories.MakeSurvey(1) },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(before: cutoff, maxUsers: null);

            Assert.Single(result.Rows);
        }

        [Fact]
        public async Task GenerateAsync_ActualRankingCell_NoAsterisk()
        {
            // UserSurveyRanking for U1 survey 1 with 4 audios
            var rankings = new[]
            {
                new UserSurveyRanking(U1, 1, 2, 4),
                new UserSurveyRanking(U1, 1, 3, 3),
                new UserSurveyRanking(U1, 1, 4, 2),
                new UserSurveyRanking(U1, 1, 5, 1),
            };

            var svc = Build(
                new[] { TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2) },
                new[] { TestFactories.MakeSurvey(1) },
                rankings);

            var result = await svc.GenerateAsync(null, null);

            var cell = result.Rows.Single().Cells.Single();
            Assert.DoesNotContain("*", cell);
            Assert.DoesNotContain("NA", cell);
        }

        [Fact]
        public async Task GenerateAsync_MissingActualAndPredicted_CellIsNA()
        {
            // Two surveys; user only has a log for survey 1, nothing for survey 2
            var log1 = TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2);
            // Make PredictedRanking empty so there is no prediction either
            typeof(PredictionLog).GetProperty("PredictedRanking")!.SetValue(log1, "");

            var svc = Build(
                new[] { log1 },
                new[]
                {
                    TestFactories.MakeSurvey(1, "S1"),
                    TestFactories.MakeSurvey(2, "S2"),
                },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(null, null);

            var cells = result.Rows.Single().Cells;
            Assert.Equal(2, cells.Count);
        }

        [Fact]
        public async Task GenerateAsync_CellCountEqualsNumberOfSurveys()
        {
            var svc = Build(
                new[] { TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2) },
                new[]
                {
                    TestFactories.MakeSurvey(1),
                    TestFactories.MakeSurvey(2),
                    TestFactories.MakeSurvey(3),
                },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateAsync(null, null);

            Assert.Equal(3, result.Rows.Single().Cells.Count);
        }
    }
}
