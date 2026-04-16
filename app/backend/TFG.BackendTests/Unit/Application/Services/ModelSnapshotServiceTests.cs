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
    public class ModelSnapshotServiceTests
    {
        private static readonly Guid U1 = TestFactories.StandardUserIds[0];
        private static readonly Guid U2 = TestFactories.StandardUserIds[1];
        private const PredictionAlgorithm Algo = PredictionAlgorithm.Svd_k2;

        private static (Mock<IPredictionLogRepository>, Mock<ISurveyRepository>, ModelSnapshotService)
            Build(IEnumerable<PredictionLog> logs)
        {
            var logRepo = new Mock<IPredictionLogRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();

            logRepo.Setup(r => r.GetLatestPerUserSurveyAsync(
                    It.IsAny<PredictionAlgorithm>(), null, null, It.IsAny<bool>()))
                .ReturnsAsync(logs);

            surveyRepo.Setup(r => r.GetAllAsync())
                .ReturnsAsync(new List<Survey>
                {
                    TestFactories.MakeSurvey(1, "Survey One"),
                    TestFactories.MakeSurvey(2, "Survey Two"),
                });

            return (logRepo, surveyRepo,
                    new ModelSnapshotService(logRepo.Object, surveyRepo.Object));
        }

        [Fact]
        public async Task GenerateAsync_CountsDistinctUsers()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo, mae: 0.5, timestamp: DateTime.UtcNow),
                TestFactories.MakeLog(U1, 2, Algo, mae: 1.0, timestamp: DateTime.UtcNow),
                TestFactories.MakeLog(U2, 1, Algo, mae: 0.0, timestamp: DateTime.UtcNow),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, null, null);

            Assert.Equal(2, result.NumUsers);
            Assert.Equal(3, result.NumRatings);
        }

        [Fact]
        public async Task GenerateAsync_ComputesCorrectGlobalMae()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo, mae: 1.0),
                TestFactories.MakeLog(U2, 1, Algo, mae: 0.0),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, null, null);

            Assert.Equal(0.5, result.GlobalMae, 5);
        }

        [Fact]
        public async Task GenerateAsync_BeforeFilter_ExcludesLaterLogs()
        {
            var cutoff = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo, timestamp: cutoff.AddDays(-1)),
                TestFactories.MakeLog(U2, 1, Algo, timestamp: cutoff.AddDays(+1)),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, before: cutoff, maxUsers: null);

            Assert.Equal(1, result.NumUsers);
        }

        [Fact]
        public async Task GenerateAsync_MaxUsersFilter_CapsUserCount()
        {
            var base_ = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo, timestamp: DateTime.UtcNow.AddHours(-2)),
                TestFactories.MakeLog(U2, 1, Algo, timestamp: DateTime.UtcNow.AddHours(-1)),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, before: null, maxUsers: 1);

            Assert.Equal(1, result.NumUsers);
        }

        [Fact]
        public async Task GenerateAsync_PerSurveyBreakdown_HasCorrectCount()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo),
                TestFactories.MakeLog(U2, 1, Algo),
                TestFactories.MakeLog(U1, 2, Algo),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, null, null);

            Assert.Equal(2, result.PerSurvey.Count);
            Assert.Equal(2, result.PerSurvey.First(s => s.SurveyId == 1).Responses);
            Assert.Equal(1, result.PerSurvey.First(s => s.SurveyId == 2).Responses);
        }

        [Fact]
        public async Task GenerateAsync_Top1Accuracy_Correct()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, Algo, top1: true),
                TestFactories.MakeLog(U2, 1, Algo, top1: false),
            };
            var (_, _, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, null, null);

            Assert.Equal(0.5, result.Top1Accuracy, 5);
        }
    }
}
