using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Exceptions;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public class UserSurveyRepositoryTests : RepositoryTestBase
    {

        private async Task SeedSurveyWithRoomsAndAudios()
        {
            var rooms = TestFactories.CreateRoomsFromInfo();
            await _db.Rooms.AddRangeAsync(rooms);

            var flamenco = await _db.MusicalGenres
                .FirstOrDefaultAsync(g => g.NameEs == "Flamenco");

            if (flamenco == null)
            {
                flamenco = new MusicalGenre(0, "Flamenco", "Flamenco", "Flamenco");
                await _db.MusicalGenres.AddAsync(flamenco);
            }

            await _db.SaveChangesAsync();

            var survey = new Survey(1, "Flamenco 1", "Flamenco 1", "Flamenco 1", flamenco.Id);
            survey.SetMusicalGenre(flamenco);

            foreach (var room in rooms)
            {
                var audio = new Audio(
                    survey.Id * 10 + room.Id,
                    survey.Id,
                    $"audio{room.Id}.wav",
                    room.Id);
                audio.SetRoom(room);
                audio.SetSurvey(survey);
                survey.AddAudio(audio);
            }

            await _db.Surveys.AddAsync(survey);
            await _db.SaveChangesAsync();
        }

        private async Task<(User user, UserSurvey us)> CreateStartedSurvey()
        {
            var user = TestFactories.MakeUser();
            await new UserRepository(_db).AddAsync(user);

            var us = new UserSurvey(user.Id, 1);
            us.Start(_surveyOneAudioIds);

            var repo = new UserSurveyRepository(_db);
            await repo.AddAsync(us);

            return (user, us);
        }

        // ── Add + GetById ─────────────────────────────────────────────────────

        [Fact]
        public async Task AddAsync_ThenGetById_ReturnsSurveyWithCorrectKeys()
        {
            var (user, _) = await CreateStartedSurvey();
            var repo = new UserSurveyRepository(_db);

            var found = await repo.GetByIdAsync(user.Id, 1);
            Assert.NotNull(found);
            Assert.Equal(user.Id, found!.UserId);
            Assert.Equal(1, found.SurveyId);
        }

        [Fact]
        public async Task AddAsync_StatusIsInProgress()
        {
            var (user, _) = await CreateStartedSurvey();
            var repo = new UserSurveyRepository(_db);

            var found = await repo.GetByIdAsync(user.Id, 1);
            Assert.Equal(SurveyStatus.InProgress, found!.Status);
        }

        [Fact]
        public async Task GetByIdAsync_UnknownPair_ReturnsNull()
        {
            var repo = new UserSurveyRepository(_db);
            Assert.Null(await repo.GetByIdAsync(Guid.NewGuid(), 99));
        }

        // ── Update ────────────────────────────────────────────────────────────

        [Fact]
        public async Task UpdateAsync_AfterCancel_StatusBecomesNotCompleted()
        {
            var (user, us) = await CreateStartedSurvey();
            var repo = new UserSurveyRepository(_db);

            us.Cancel();
            await repo.UpdateAsync(us);

            var updated = await repo.GetByIdAsync(user.Id, 1);
            Assert.Equal(SurveyStatus.NotCompleted, updated!.Status);
        }

        [Fact]
        public async Task UpdateAsync_UnknownUserSurvey_ThrowsEntityNotFoundException()
        {
            var repo = new UserSurveyRepository(_db);
            var ghost = new UserSurvey(Guid.NewGuid(), 1);
            ghost.Start(_surveyOneAudioIds);

            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => repo.UpdateAsync(ghost));
        }

        // ── GetAllByUserId ────────────────────────────────────────────────────

        [Fact]
        public async Task GetAllByUserIdAsync_ReturnsOnlyThatUsersRows()
        {
            var userRepo = new UserRepository(_db);
            var u1 = TestFactories.MakeUser();
            var u2 = TestFactories.MakeUser();
            await userRepo.AddAsync(u1);
            await userRepo.AddAsync(u2);

            var usRepo = new UserSurveyRepository(_db);

            var s1 = new UserSurvey(u1.Id, 1); s1.Start(_surveyOneAudioIds);
            var s2 = new UserSurvey(u2.Id, 1); s2.Start(_surveyOneAudioIds);
            await usRepo.AddAsync(s1);
            await usRepo.AddAsync(s2);

            var result = (await usRepo.GetAllByUserIdAsync(u1.Id)).ToList();

            Assert.Single(result);
            Assert.Equal(u1.Id, result.Single().UserId);
        }

        [Fact]
        public async Task GetAllByUserIdAsync_NoEntries_ReturnsEmpty()
        {
            var repo = new UserSurveyRepository(_db);
            var result = await repo.GetAllByUserIdAsync(Guid.NewGuid());
            Assert.Empty(result);
        }

        // ── GetAllRankings ────────────────────────────────────────────────────

        [Fact]
        public async Task GetAllRankingsAsync_NoRankings_ReturnsEmpty()
        {
            var repo = new UserSurveyRepository(_db);
            var result = await repo.GetAllRankingsAsync();
            Assert.Empty(result);
        }
    }
}
