using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Predictions;
using TFG.Application.UseCases.Surveys;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases.Surveys
{
    public class RecordChoiceUseCaseTests
    {
        private static (RecordChoiceUseCase uc,
                         Mock<IUserSurveyRepository> usRepo,
                         Mock<IPredictionLogRepository> logRepo,
                         Guid userId)
            Build(UserSurvey? userSurvey = null,
                  IEnumerable<IPredictionModel>? models = null)
        {
            var userId = userSurvey?.UserId ?? Guid.NewGuid();
            var us = userSurvey ?? UseCaseTestHelpers.StartedSurvey(userId);
            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();
            var logRepo = new Mock<IPredictionLogRepository>();

            var survey = UseCaseTestHelpers.SurveyWithAudios(1, "Survey 1", 4);

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync(us);
            usRepo.Setup(r => r.GetAllRankingsAsync())
                  .ReturnsAsync(Array.Empty<UserSurveyRanking>());
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(survey);
            surveyRepo.Setup(r => r.GetAllAsync())
                      .ReturnsAsync(new[] { survey });
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));
            logRepo.Setup(r => r.GetAverageMaeAsync(
                    It.IsAny<int>(), It.IsAny<PredictionAlgorithm>(), It.IsAny<bool>()))
                   .ReturnsAsync((double?)null);

            var uc = new RecordChoiceUseCase(
                usRepo.Object, surveyRepo.Object, userRepo.Object,
                logRepo.Object, models ?? Array.Empty<IPredictionModel>());

            return (uc, usRepo, logRepo, userId);
        }

        [Fact]
        public async Task ExecuteAsync_FirstChoice_ReturnsFalse()
        {
            var (uc, _, _, userId) = Build();
            var req = new RecordChoiceRequest { UserId = userId.ToString(), PreferRight = false };

            var result = await uc.ExecuteAsync(1, req);

            Assert.False(result);
        }

        [Fact]
        public async Task ExecuteAsync_EachChoice_CallsUpdateAsync()
        {
            var (uc, usRepo, _, userId) = Build();
            var req = new RecordChoiceRequest { UserId = userId.ToString(), PreferRight = false };

            await uc.ExecuteAsync(1, req);

            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_SurveyNotFound_ThrowsNotFound()
        {
            var surveyRepo = new Mock<ISurveyRepository>();
            surveyRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Survey?)null);

            var uc = new RecordChoiceUseCase(
                new Mock<IUserSurveyRepository>().Object,
                surveyRepo.Object,
                new Mock<IUserRepository>().Object,
                new Mock<IPredictionLogRepository>().Object,
                Array.Empty<IPredictionModel>());

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                uc.ExecuteAsync(99, new() { UserId = Guid.NewGuid().ToString() }));

            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_UserNotFound_ThrowsNotFound()
        {
            var userId = Guid.NewGuid();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();
            var usRepo = new Mock<IUserSurveyRepository>();

            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(TestFactories.MakeSurvey(1, "Survey 1", 4, "Flamenco"));
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync((User?)null);

            var uc = new RecordChoiceUseCase(
                usRepo.Object, surveyRepo.Object, userRepo.Object,
                new Mock<IPredictionLogRepository>().Object,
                Array.Empty<IPredictionModel>());

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                uc.ExecuteAsync(1, new() { UserId = userId.ToString() }));

            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_NotStarted_ThrowsBadRequest()
        {
            var userId = Guid.NewGuid();
            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync((UserSurvey?)null);
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(TestFactories.MakeSurvey(1, "Survey 1", 4, "Flamenco"));
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            var uc = new RecordChoiceUseCase(
                usRepo.Object, surveyRepo.Object, userRepo.Object,
                new Mock<IPredictionLogRepository>().Object,
                Array.Empty<IPredictionModel>());

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                uc.ExecuteAsync(1, new() { UserId = userId.ToString() }));

            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_WhenFinished_LogsPredictionsForEachModel()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);

            var mockModel = new Mock<IPredictionModel>();
            mockModel.Setup(m => m.Algorithm).Returns(PredictionAlgorithm.Svd_k2);
            mockModel.Setup(m => m.PredictRanking(
                    It.IsAny<Guid>(), It.IsAny<int>(),
                    It.IsAny<IReadOnlyList<int>>(),
                    It.IsAny<IReadOnlyList<RankingEntry>>(),
                    It.IsAny<IReadOnlyList<AudioInfo>>(),
                    It.IsAny<IReadOnlyList<RoomInfo>>()))
                     .Returns(new Dictionary<int, int> { { 2, 4 }, { 3, 3 }, { 4, 2 }, { 5, 1 } });

            var (uc, _, logRepo, _) = Build(us, new[] { mockModel.Object });
            var req = new RecordChoiceRequest { UserId = userId.ToString(), PreferRight = false };

            bool finished = false;
            for (int i = 0; i < 5 && !finished; i++)
                finished = await uc.ExecuteAsync(1, req);

            if (finished)
                logRepo.Verify(r => r.AddAsync(It.IsAny<PredictionLog>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_WhenFinished_ReturnsTrueOnLastChoice()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);
            var (uc, _, _, _) = Build(us);
            var req = new RecordChoiceRequest { UserId = userId.ToString(), PreferRight = false };

            bool? lastResult = null;
            for (int i = 0; i < 5; i++)
            {
                lastResult = await uc.ExecuteAsync(1, req);
                if (lastResult == true) break;
            }

            Assert.True(lastResult);
        }

        [Fact]
        public async Task ExecuteAsync_NullPredictionFromModel_DoesNotAddLog()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);

            var mockModel = new Mock<IPredictionModel>();
            mockModel.Setup(m => m.Algorithm).Returns(PredictionAlgorithm.Svd_k2);
            mockModel.Setup(m => m.PredictRanking(
                    It.IsAny<Guid>(), It.IsAny<int>(),
                    It.IsAny<IReadOnlyList<int>>(),
                    It.IsAny<IReadOnlyList<RankingEntry>>(),
                    It.IsAny<IReadOnlyList<AudioInfo>>(),
                    It.IsAny<IReadOnlyList<RoomInfo>>()))
                     .Returns((Dictionary<int, int>?)null);  // model returns null = insufficient data

            var (uc, _, logRepo, _) = Build(us, new[] { mockModel.Object });
            var req = new RecordChoiceRequest { UserId = userId.ToString(), PreferRight = false };

            for (int i = 0; i < 5; i++)
                if (await uc.ExecuteAsync(1, req)) break;

            logRepo.Verify(r => r.AddAsync(It.IsAny<PredictionLog>()), Times.Never);
        }
    }
}
