using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public abstract class RepositoryTestBase : IAsyncLifetime
    {
        protected readonly IntegrationFactory _factory;
        protected AppDbContext _db = null!;
        private IServiceScope _scope = null!;

        // Will be populated after seeding
        protected List<int> _surveyOneAudioIds = null!;

        protected RepositoryTestBase()
        {
            _factory = new IntegrationFactory();
        }

        public virtual async Task InitializeAsync()
        {
            await _factory.InitializeAsync();

            _scope = _factory.Services.CreateScope();
            _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Ensure database is created for this context
            await _db.Database.EnsureCreatedAsync();

            // Seed additional data
            await SeedSurveyWithRoomsAndAudios();

            // Load audio IDs
            _surveyOneAudioIds = await _db.Audios
                .Where(a => a.SurveyId == 1)
                .Select(a => a.Id)
                .ToListAsync();
        }

        public virtual async Task DisposeAsync()
        {
            // Clean up in reverse order
            if (_db != null)
            {
                await _db.Database.EnsureDeletedAsync();
                await _db.DisposeAsync();
            }
            _scope?.Dispose();
            await _factory.DisposeAsync();
        }

        // Seeds a survey (id=1) with 4 rooms and 4 audios using TestFactories.
        // Also creates survey id=2 for tests that need multiple surveys.
        protected async Task SeedSurveyWithRoomsAndAudios()
        {
            // Skip if already seeded
            if (await _db.Surveys.AnyAsync(s => s.Id == 1))
                return;

            // Create rooms
            var rooms = TestFactories.CreateRoomsFromInfo();
            await _db.Rooms.AddRangeAsync(rooms);

            // Get or create Flamenco genre
            var flamenco = await _db.MusicalGenres
                .FirstOrDefaultAsync(g => g.NameEs == "Flamenco");

            if (flamenco == null)
            {
                flamenco = new MusicalGenre(0, "Flamenco", "Flamenco", "Flamenco");
                await _db.MusicalGenres.AddAsync(flamenco);
            }

            await _db.SaveChangesAsync();

            // Create survey 1
            var survey1 = new Survey(1,"Flamenco 1","Flamenco 1","Flamenco 1", flamenco.Id);
            survey1.SetMusicalGenre(flamenco);
            AddAudiosToSurvey(survey1, rooms);
            await _db.Surveys.AddAsync(survey1);

            // Create survey 2 (for tests that need multiple surveys)
            var survey2 = new Survey(2, "Flamenco 2", "Flamenco 2", "Flamenco 2", flamenco.Id);
            survey2.SetMusicalGenre(flamenco);
            AddAudiosToSurvey(survey2, rooms);
            await _db.Surveys.AddAsync(survey2);

            await _db.SaveChangesAsync();
        }

        // Helper to add audios to a survey using the standard room set.
        private void AddAudiosToSurvey(Survey survey, List<Room> rooms)
        {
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
        }

        private async Task SeedMusicalGenresIfNeeded()
        {
            if (!await _db.MusicalGenres.AnyAsync())
            {
                await _db.MusicalGenres.AddRangeAsync(
                    new MusicalGenre(1, "Rock", "Rock", "Rock"),
                    new MusicalGenre(2, "Pop", "Pop", "Pop"),
                    new MusicalGenre(3, "Jazz","Jazz", "Jazz"),
                    new MusicalGenre(4,"Classical" ,"Classical", "Classical"),
                    new MusicalGenre(5,"Electronic" ,"Electronic", "Electronic")
                );
                await _db.SaveChangesAsync();
            }
        }

        [Fact]
public async Task VerifyDbContextConfiguration()
{
    // Verificar que podemos guardar y recuperar datos
    var genre = new MusicalGenre(100, "TestGenre", "TestGenre", "TestGenre");
    await _db.MusicalGenres.AddAsync(genre);
    await _db.SaveChangesAsync();
    
    var retrieved = await _db.MusicalGenres.FirstOrDefaultAsync(g => g.NameEs == "TestGenre");
    Assert.NotNull(retrieved);
}

        // Creates a started UserSurvey for a given user.
        protected async Task<(User user, UserSurvey us)> CreateStartedSurvey(Guid? userId = null)
        {
            var user = TestFactories.MakeUser(userId);
            await new UserRepository(_db).AddAsync(user);

            var us = new UserSurvey(user.Id, 1);
            us.Start(_surveyOneAudioIds);

            var repo = new UserSurveyRepository(_db);
            await repo.AddAsync(us);

            return (user, us);
        }

        // Helper to add genres to a user.
        protected async Task AddGenresToUser(User user, params string[] genreNames)
        {
            var genres = await _db.MusicalGenres
                .Where(g => genreNames.Contains(g.NameEs))
                .ToListAsync();

            foreach (var genre in genres)
            {
                user.AddGenre(genre);
            }

            await _db.SaveChangesAsync();
        }
    }
}
