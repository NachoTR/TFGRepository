using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.UseCases.Surveys;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases.Surveys
{
    public class GetNextComparisonUseCaseTests
    {
        private static readonly int[] SurveyAudioIds = UseCaseTestHelpers.AudioIds;

        // Builds a fully wired use case for survey 1 with 4 audios.
        // existingUs = null simulates a first visit.
        private static (GetNextComparisonUseCase uc,
                         Mock<IUserSurveyRepository> usRepo)
            Build(Guid userId, UserSurvey? existingUs)
        {
            UseCaseTestHelpers.ConfigureStaticFiles();

            var survey = UseCaseTestHelpers.SurveyWithAudios(1);
            var user = TestFactories.MakeUser(userId);

            var usRepo = new Mock<IUserSurveyRepository>();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            usRepo.Setup(r => r.GetByIdAsync(userId, 1)).ReturnsAsync(existingUs);
            surveyRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(survey);
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

            return (new GetNextComparisonUseCase(
                        usRepo.Object, surveyRepo.Object, userRepo.Object),
                    usRepo);
        }

        // ── Error paths ───────────────────────────────────────────────────────

        [Fact]
        public async Task ExecuteAsync_SurveyNotFound_Throws404()
        {
            UseCaseTestHelpers.ConfigureStaticFiles();
            var surveyRepo = new Mock<ISurveyRepository>();
            surveyRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Survey?)null);

            var uc = new GetNextComparisonUseCase(
                new Mock<IUserSurveyRepository>().Object,
                surveyRepo.Object,
                new Mock<IUserRepository>().Object);

            var ex = await Assert.ThrowsAsync<HttpException>(
                () => uc.ExecuteAsync(Guid.NewGuid(), 99));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_UserNotFound_Throws404()
        {
            UseCaseTestHelpers.ConfigureStaticFiles();
            var surveyRepo = new Mock<ISurveyRepository>();
            var userRepo = new Mock<IUserRepository>();

            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(UseCaseTestHelpers.SurveyWithAudios(1));
            userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                    .ReturnsAsync((User?)null);

            var uc = new GetNextComparisonUseCase(
                new Mock<IUserSurveyRepository>().Object,
                surveyRepo.Object, userRepo.Object);

            var ex = await Assert.ThrowsAsync<HttpException>(
                () => uc.ExecuteAsync(Guid.NewGuid(), 1));
            Assert.Equal(404, ex.StatusCode);
        }

        // ── Branch 1: first visit (UserSurvey == null) ────────────────────────
        // Expected: create a new UserSurvey in InProgress and call AddAsync.
        [Fact]
        public async Task ExecuteAsync_FirstVisit_CallsAddAsyncWithInProgressSurvey()
        {
            var userId = Guid.NewGuid();
            var (uc, usRepo) = Build(userId, existingUs: null);

            UserSurvey? captured = null;
            usRepo.Setup(r => r.AddAsync(It.IsAny<UserSurvey>()))
                  .Callback<UserSurvey>(s => captured = s);

            await uc.ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.AddAsync(It.IsAny<UserSurvey>()), Times.Once);
            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Never);
            Assert.NotNull(captured);
            Assert.Equal(SurveyStatus.InProgress, captured!.Status);
        }

        // ── Branch 2: survey already in progress ──────────────────────────────
        // Expected: continue as-is — neither AddAsync nor UpdateAsync is called.

        [Fact]
        public async Task ExecuteAsync_InProgress_NeitherAddNorUpdateCalled()
        {
            var userId = Guid.NewGuid();
            var us = new UserSurvey(userId, 1);
            us.Start(SurveyAudioIds.ToList());

            var (uc, usRepo) = Build(userId, existingUs: us);

            await uc.ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.AddAsync(It.IsAny<UserSurvey>()), Times.Never);
            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Never);
        }

        // ── Branch 3a: completed survey ───────────────────────────────────────
        // Expected: restart and call UpdateAsync (not AddAsync).
        [Fact]
        public async Task ExecuteAsync_Completed_RestartsAndCallsUpdateAsync()
        {
            var userId = Guid.NewGuid();
            var us = new UserSurvey(userId, 1);
            us.Start(SurveyAudioIds.ToList());
            while (!us.RecordChoice(false)) { }
            Assert.Equal(SurveyStatus.Completed, us.Status);

            UserSurvey? captured = null;
            var (uc, usRepo) = Build(userId, existingUs: us);
            usRepo.Setup(r => r.UpdateAsync(It.IsAny<UserSurvey>()))
                  .Callback<UserSurvey>(s => captured = s);

            await uc.ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Once);
            usRepo.Verify(r => r.AddAsync(It.IsAny<UserSurvey>()), Times.Never);
            Assert.Equal(SurveyStatus.InProgress, captured!.Status);
        }

        // ── Branch 3b: cancelled (NotCompleted) survey ────────────────────────
        // Expected: same restart behaviour as completed.
        [Fact]
        public async Task ExecuteAsync_NotCompleted_RestartsAndCallsUpdateAsync()
        {
            var userId = Guid.NewGuid();
            var us = new UserSurvey(userId, 1);
            us.Start(SurveyAudioIds.ToList());
            us.Cancel();
            Assert.Equal(SurveyStatus.NotCompleted, us.Status);

            UserSurvey? captured = null;
            var (uc, usRepo) = Build(userId, existingUs: us);
            usRepo.Setup(r => r.UpdateAsync(It.IsAny<UserSurvey>()))
                  .Callback<UserSurvey>(s => captured = s);

            await uc.ExecuteAsync(userId, 1);

            usRepo.Verify(r => r.UpdateAsync(It.IsAny<UserSurvey>()), Times.Once);
            usRepo.Verify(r => r.AddAsync(It.IsAny<UserSurvey>()), Times.Never);
            Assert.Equal(SurveyStatus.InProgress, captured!.Status);
        }
    }
}
