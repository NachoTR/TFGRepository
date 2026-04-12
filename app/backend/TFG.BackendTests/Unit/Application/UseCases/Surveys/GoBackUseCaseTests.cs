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
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases.Surveys
{
    public class GoBackUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_AfterOneChoice_CallsUpdateAsync()
        {
            var userId = Guid.NewGuid();
            var us = UseCaseTestHelpers.StartedSurvey(userId);
            us.RecordChoice(false);  // make one choice so GoBack has something to revert

            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync(us);
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(TestFactories.MakeSurvey(1, "Survey 1", 4, "Flamenco"));
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            await new GoBackUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object)
                .ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_SurveyNotFound_ThrowsNotFound()
        {
            var surveyRepo = new Mock<ISurveyRepository>();
            surveyRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Survey?)null);

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new GoBackUseCase(
                    new Mock<IUserSurveyRepository>().Object,
                    surveyRepo.Object,
                    new Mock<IUserRepository>().Object)
                .ExecuteAsync(Guid.NewGuid(), 99));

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
                new GoBackUseCase(usRepo.Object, surveyRepo.Object, userRepo.Object)
                    .ExecuteAsync(userId, 1));

            Assert.Equal(400, ex.StatusCode);
        }
    }
}
