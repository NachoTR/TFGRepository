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
    public class SurveyStatsServiceTests
    {
        private static readonly Guid U1 = TestFactories.StandardUserIds[0];
        private static readonly Guid U2 = TestFactories.StandardUserIds[1];
        private const PredictionAlgorithm Algo = PredictionAlgorithm.Svd_k2;
        private const int SurveyId = 1;

        private static (Mock<IPredictionLogRepository>, SurveyStatsService) Build(
            IEnumerable<PredictionLog> logs)
        {
            var logRepo = new Mock<IPredictionLogRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();

            logRepo.Setup(r => r.GetLatestPerUserSurveyAsync(
                    It.IsAny<PredictionAlgorithm>(), null, null, It.IsAny<bool>()))
                .ReturnsAsync(logs);

            surveyRepo.Setup(r => r.GetByIdAsync(SurveyId))
                .ReturnsAsync(TestFactories.MakeSurvey(SurveyId, "Flamenco 1"));

            return (logRepo, new SurveyStatsService(logRepo.Object, surveyRepo.Object));
        }

        [Fact]
        public async Task GenerateAsync_FiltersToCorrectSurvey()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, SurveyId, Algo, mae: 0.5),
                TestFactories.MakeLog(U2, SurveyId, Algo, mae: 1.0),
                TestFactories.MakeLog(U1, 99,       Algo, mae: 2.0), // different survey
            };
            var (_, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, SurveyId, null, null);

            Assert.Equal(2, result.TimesAnswered);
            Assert.Equal(0.75, result.AvgMae, 5);
        }

        [Fact]
        public async Task GenerateAsync_VarianceMae_Correct()
        {
            // MAE values: 0 and 2 → mean=1, variance = (1²+1²)/2 = 1
            var logs = new[]
            {
                TestFactories.MakeLog(U1, SurveyId, Algo, mae: 0.0),
                TestFactories.MakeLog(U2, SurveyId, Algo, mae: 2.0),
            };
            var (_, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, SurveyId, null, null);

            Assert.Equal(1.0, result.VarianceMae, 5);
        }

        [Fact]
        public async Task GenerateAsync_MaxUsers_LimitsResults()
        {
            var logs = new[]
            {
                TestFactories.MakeLog(U1, SurveyId, Algo, timestamp: DateTime.UtcNow.AddHours(-2)),
                TestFactories.MakeLog(U2, SurveyId, Algo, timestamp: DateTime.UtcNow.AddHours(-1)),
            };
            var (_, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, SurveyId, null, maxUsers: 1);

            Assert.Equal(1, result.TimesAnswered);
        }

        [Fact]
        public async Task GenerateAsync_SurveyTitle_MatchesSurvey()
        {
            var logs = new[] { TestFactories.MakeLog(U1, SurveyId, Algo) };
            var (_, svc) = Build(logs);

            var result = await svc.GenerateAsync(Algo, SurveyId, null, null);

            Assert.Equal("Flamenco 1", result.SurveyTitle);
        }
    }
}
