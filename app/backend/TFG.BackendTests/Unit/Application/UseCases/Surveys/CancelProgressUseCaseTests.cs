using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.UseCases.Surveys;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;
using TFG.Domain.Entities.Enums;

namespace TFG.BackendTests.Unit.Application.UseCases.Surveys
{
    public class CancelProgressUseCaseTests
    {
        private static (CancelProgressUseCase uc,
                         Mock<IUserSurveyRepository> usRepo,
                         Guid userId)
            BuildInProgress()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);
            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync(us);
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(TestFactories.MakeSurvey(1, "Survey 1", 4, "Flamenco"));
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            return (new CancelProgressUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object),
                    usRepo, userId);
        }

        [Fact]
        public async Task ExecuteAsync_InProgress_CallsUpdateWithNotCompletedStatus()
        {
            var (uc, usRepo, userId) = BuildInProgress();

            await uc.ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.UpdateAsync(It.Is<UserSurvey>(s =>
                s.Status == SurveyStatus.NotCompleted)), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_SurveyNotFound_ThrowsNotFound()
        {
            var surveyRepo = new Mock<ISurveyRepository>();
            surveyRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Survey?)null);

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CancelProgressUseCase(
                    new Mock<IUserSurveyRepository>().Object,
                    surveyRepo.Object,
                    new Mock<IUserRepository>().Object)
                .ExecuteAsync(Guid.NewGuid(), 99));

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

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CancelProgressUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object)
                    .ExecuteAsync(userId, 1));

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

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CancelProgressUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object)
                    .ExecuteAsync(userId, 1));

            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_AlreadyCompleted_ThrowsBadRequest()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);
            // Drive survey to completion
            while (!us.RecordChoice(false)) { }

            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync(us);
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(TestFactories.MakeSurvey(1, "Survey 1", 4, "Flamenco"));
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CancelProgressUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object)
                    .ExecuteAsync(userId, 1));

            Assert.Equal(400, ex.StatusCode);
        }
    }
}
