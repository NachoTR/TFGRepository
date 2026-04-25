using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.UseCases.Surveys;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;
using TFG.Application.Interfaces.Predictions;
using TFG.Infrastructure.PredictionModels;

namespace TFG.BackendTests.Unit.Application.UseCases.Surveys
{
    public class GetUserSurveyStatusesUseCaseTests
    {
        private static readonly IEnumerable<IPredictionModel> _models = new List<IPredictionModel> { new RankNetPredictionModel() };

        private static GetUserSurveyStatusesUseCase Build(
            Guid userId,
            User user,
            IEnumerable<Survey> surveys,
            IEnumerable<UserSurvey>? userSurveys = null,
            Func<int, IEnumerable<PredictionLog>>? logsForSurvey = null)
        {
            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();
            var logRepo = new Mock<IPredictionLogRepository>();

            usRepo.Setup(r => r.GetAllByUserIdAsync(userId))
                  .ReturnsAsync(userSurveys ?? Array.Empty<UserSurvey>());
            surveyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(surveys);
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

            logRepo.Setup(r => r.GetLatestPerUserForSurveyAsync(It.IsAny<int>(),It.IsAny<bool>()))
                   .Returns((int sid, bool excludeFirst) => Task.FromResult(
                       logsForSurvey != null
                           ? logsForSurvey(sid)
                           : Array.Empty<PredictionLog>() as IEnumerable<PredictionLog>));

            return (new GetUserSurveyStatusesUseCase(
                usRepo.Object, surveyRepo.Object, userRepo.Object, logRepo.Object,_models));
        }

        // ── Error paths ───────────────────────────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_UserNotFound_Throws404()
        {
            var userId = Guid.NewGuid();
            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();
            var logRepo = new Mock<IPredictionLogRepository>();

            surveyRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(Array.Empty<Survey>());
            usRepo.Setup(r => r.GetAllByUserIdAsync(userId)).ReturnsAsync(Array.Empty<UserSurvey>());
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            var uc = new GetUserSurveyStatusesUseCase(
                usRepo.Object, surveyRepo.Object, userRepo.Object, logRepo.Object, _models);

            var ex = await Assert.ThrowsAsync<HttpException>(() => uc.ExecuteAsync(userId));
            Assert.Equal(404, ex.StatusCode);
        }

        // ── Result structure ──────────────────────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_ReturnsOneEntryPerSurvey()
        {
            var userId = Guid.NewGuid();
            var surveys = Enumerable.Range(1, 3)
                .Select(i => UseCaseTestHelpers.SurveyWithAudios(i, $"S{i}"))
                .ToList();

            var uc = Build(userId, TestFactories.MakeUser(userId), surveys);
            var result = await uc.ExecuteAsync(userId);

            Assert.Equal(3, result.UserSurveyStatuses.Count);
        }

        [Fact]
        public async Task ExecuteAsync_NoUserSurveys_AllStatusesAreNotCompleted()
        {
            var userId = Guid.NewGuid();
            var surveys = new[]
            {
                UseCaseTestHelpers.SurveyWithAudios(1),
                UseCaseTestHelpers.SurveyWithAudios(2),
            };

            var uc = Build(userId, TestFactories.MakeUser(userId), surveys);
            var result = await uc.ExecuteAsync(userId);

            Assert.All(result.UserSurveyStatuses,
                dto => Assert.Equal("not-completed", dto.Status));
        }

        // ── Status mapping ────────────────────────────────────────────────────

        [Theory]
        [InlineData(false, "in-progress")]   // started but not finished
        public async Task ExecuteAsync_InProgressSurvey_StatusStringIsInProgress(
            bool finish, string expected)
        {
            var userId = Guid.NewGuid();
            var survey = UseCaseTestHelpers.SurveyWithAudios(1);
            var us = new UserSurvey(userId, 1);
            us.Start(new List<int> { 11, 12, 13, 14 });

            var uc = Build(
                userId, TestFactories.MakeUser(userId),
                new[] { survey }, new[] { us });

            var result = await uc.ExecuteAsync(userId);
            Assert.Equal(expected, result.UserSurveyStatuses.Single().Status);
        }

        [Fact]
        public async Task ExecuteAsync_CompletedSurvey_StatusStringIsCompleted()
        {
            var userId = Guid.NewGuid();
            var survey = UseCaseTestHelpers.SurveyWithAudios(1);
            var us = new UserSurvey(userId, 1);
            us.Start(new List<int> { 11, 12, 13, 14 });
            while (!us.RecordChoice(false)) { }

            var uc = Build(
                userId, TestFactories.MakeUser(userId),
                new[] { survey }, new[] { us });

            var result = await uc.ExecuteAsync(userId);
            Assert.Equal("completed", result.UserSurveyStatuses.Single().Status);
        }

        // ── Ordering: completed surveys last ──────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_CompletedSurveys_AlwaysAtBottom()
        {
            var userId = Guid.NewGuid();

            var surveys = new[]
            {
                UseCaseTestHelpers.SurveyWithAudios(1, "Completed"),
                UseCaseTestHelpers.SurveyWithAudios(2, "NotStarted A"),
                UseCaseTestHelpers.SurveyWithAudios(3, "NotStarted B"),
            };

            var us = new UserSurvey(userId, 1);
            us.Start(new List<int> { 11, 12, 13, 14 });
            while (!us.RecordChoice(false)) { }

            var uc = Build(
                userId, TestFactories.MakeUser(userId),
                surveys, new[] { us });

            var result = await uc.ExecuteAsync(userId);

            Assert.Equal("completed", result.UserSurveyStatuses.Last().Status);
            Assert.Equal(1, result.UserSurveyStatuses.Last().SurveyId);
        }

        [Fact]
        public async Task ExecuteAsync_MultipleCompletedSurveys_AllAfterNonCompleted()
        {
            var userId = Guid.NewGuid();
            var surveys = Enumerable.Range(1, 4)
                .Select(i => UseCaseTestHelpers.SurveyWithAudios(i, $"S{i}"))
                .ToList();

            // Surveys 1 and 2 completed; 3 and 4 not started
            var userSurveys = new List<UserSurvey>();
            foreach (var id in new[] { 1, 2 })
            {
                var us = new UserSurvey(userId, id);
                us.Start(Enumerable.Range(1, 4).Select(i => id * 10 + i).ToList());
                while (!us.RecordChoice(false)) { }
                userSurveys.Add(us);
            }

            var uc = Build(
                userId, TestFactories.MakeUser(userId),
                surveys, userSurveys);

            var result = await uc.ExecuteAsync(userId);
            var statuses = result.UserSurveyStatuses;

            int lastNonCompleted = statuses.FindLastIndex(s => s.Status != "completed");
            int firstCompleted = statuses.FindIndex(s => s.Status == "completed");

            Assert.True(lastNonCompleted < firstCompleted,
                "All non-completed surveys must appear before any completed survey.");
        }

        // ── Ordering: preferred genres first ──────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_PreferredGenreSurvey_AppearsBeforeOthers()
        {
            var userId = Guid.NewGuid();
            var user = UseCaseTestHelpers.MakeUserWithGenres(userId, (1, "Rock"));

            // Survey 1 is preferred (genre 1), Survey 2 is not (genre 4)
            var s1 = UseCaseTestHelpers.SurveyWithAudios(1, "Rock Survey", genreId: 1);
            var s2 = UseCaseTestHelpers.SurveyWithAudios(2, "Flamenco Survey", genreId: 4);

            // Set MusicalGenreId so IsPreferred check in the use case matches
            typeof(Survey).GetProperty("MusicalGenreId",
                BindingFlags.Public | BindingFlags.Instance)
                ?.SetValue(s1, 1);

            var uc = Build(userId, user, new[] { s1, s2 });
            var result = await uc.ExecuteAsync(userId);

            var pos1 = result.UserSurveyStatuses.FindIndex(s => s.SurveyId == 1);
            var pos2 = result.UserSurveyStatuses.FindIndex(s => s.SurveyId == 2);

            Assert.True(pos1 < pos2,
                $"Preferred-genre survey should rank before non-preferred (got {pos1} vs {pos2}).");
        }

        // ── Scoring: model disagreement ───────────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_HigherModelDisagreement_RanksHigher()
        {
            var userId = Guid.NewGuid();
            var user = TestFactories.MakeUser(userId);

            var s1 = UseCaseTestHelpers.SurveyWithAudios(1, "High disagreement");
            var s2 = UseCaseTestHelpers.SurveyWithAudios(2, "Low disagreement");

            // Survey 1: Svd_k2 predicts 4-3-2-1, SvdFunk predicts 1-2-3-4 → max variance
            var s1Logs = new[]
            {
                UseCaseTestHelpers.MakeLogWithPredicted(userId, 1, PredictionAlgorithm.Svd_k2,
                    predicted: new() { { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 1 } }),
                UseCaseTestHelpers.MakeLogWithPredicted(userId, 1, PredictionAlgorithm.FunkSvd,
                    predicted: new() { { 2, 1 }, { 3, 2 }, { 4, 3 }, { 5, 4 } }),
            };

            // Survey 2: both algorithms predict the same ranking → variance = 0
            var s2Logs = new[]
            {
                UseCaseTestHelpers.MakeLogWithPredicted(userId, 2, PredictionAlgorithm.Svd_k2,
                    predicted: new() { { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 1 } }),
                UseCaseTestHelpers.MakeLogWithPredicted(userId, 2, PredictionAlgorithm.FunkSvd,
                    predicted: new() { { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 1 } }),
            };

            var uc = Build(userId, user, new[] { s1, s2 },
                logsForSurvey: sid => sid == 1 ? s1Logs : s2Logs);

            var result = await uc.ExecuteAsync(userId);
            var pos1 = result.UserSurveyStatuses.FindIndex(s => s.SurveyId == 1);
            var pos2 = result.UserSurveyStatuses.FindIndex(s => s.SurveyId == 2);

            Assert.True(pos1 < pos2,
                $"Survey with higher model disagreement should rank first (pos {pos1} vs {pos2}).");
        }

        // ── No-data defaults ──────────────────────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_NoLogs_StillReturnsAllSurveysWithoutThrowing()
        {
            var userId = Guid.NewGuid();
            var surveys = Enumerable.Range(1, 5)
                .Select(i => UseCaseTestHelpers.SurveyWithAudios(i, $"S{i}"))
                .ToList();

            var uc = Build(userId, TestFactories.MakeUser(userId), surveys);

            var ex = await Record.ExceptionAsync(() => uc.ExecuteAsync(userId));
            var result = await uc.ExecuteAsync(userId);

            Assert.Null(ex);
            Assert.Equal(5, result.UserSurveyStatuses.Count);
        }
    }
}
