using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Exceptions;
using TFG.Infrastructure.Persistence.Entities.Enums;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public class UserRepositoryTests : RepositoryTestBase
    {

        // ── Add + GetById ─────────────────────────────────────────────────────

        [Fact]
        public async Task AddAsync_ThenGetById_ReturnsPersistedUser()
        {
            var repo = new UserRepository(_db);
            var user = TestFactories.MakeUser();

            await repo.AddAsync(user);
            var found = await repo.GetByIdAsync(user.Id);

            Assert.NotNull(found);
            Assert.Equal(user.Id, found!.Id);
            Assert.Equal(PreferredLanguage.Es, found.PreferredLanguage);
        }

        [Fact]
        public async Task GetByIdAsync_UnknownId_ReturnsNull()
        {
            var repo = new UserRepository(_db);
            Assert.Null(await repo.GetByIdAsync(Guid.NewGuid()));
        }

        // ── Update ────────────────────────────────────────────────────────────

        [Fact]
        public async Task UpdateAsync_ChangesPreferredLanguage()
        {
            var repo = new UserRepository(_db);
            var user = TestFactories.MakeUser();
            await repo.AddAsync(user);

            user.SetLanguage(PreferredLanguage.En);
            await repo.UpdateAsync(user);

            var updated = await repo.GetByIdAsync(user.Id);
            Assert.Equal(PreferredLanguage.En, updated!.PreferredLanguage);
        }

        [Fact]
        public async Task UpdateAsync_ReplacesGenres()
        {
            _db.ChangeTracker.Clear();

            var user = TestFactories.MakeUser();
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var rock = await _db.MusicalGenres.FirstAsync(g => g.MusicalGenreName == "Rock");
            var jazz = await _db.MusicalGenres.FirstAsync(g => g.MusicalGenreName == "Jazz");

            user.AddGenre(rock);
            await _db.SaveChangesAsync();

            _db.ChangeTracker.Clear();
            var updated = await _db.Users
                .Include(u => u.MusicalGenres)
                .FirstAsync(u => u.Id == user.Id);
            Assert.Single(updated.MusicalGenres);
            Assert.Equal("Rock", updated.MusicalGenres.Single().MusicalGenreName);

            updated.ReplaceGenres(new[] { jazz });
            await _db.SaveChangesAsync();

            _db.ChangeTracker.Clear();
            var final = await _db.Users
                .Include(u => u.MusicalGenres)
                .FirstAsync(u => u.Id == user.Id);
            Assert.Single(final.MusicalGenres);
            Assert.Equal("Jazz", final.MusicalGenres.Single().MusicalGenreName);
        }

        [Fact]
        public async Task UpdateAsync_UnknownUser_ThrowsEntityNotFoundException()
        {
            var repo = new UserRepository(_db);
            var ghost = TestFactories.MakeUser();

            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => repo.UpdateAsync(ghost));
        }

        // ── Delete ────────────────────────────────────────────────────────────

        [Fact]
        public async Task DeleteAsync_ExistingUser_RemovesFromDatabase()
        {
            var repo = new UserRepository(_db);
            var user = TestFactories.MakeUser();
            await repo.AddAsync(user);

            await repo.DeleteAsync(user.Id);

            Assert.Null(await repo.GetByIdAsync(user.Id));
        }

        [Fact]
        public async Task DeleteAsync_UnknownUser_ThrowsEntityNotFoundException()
        {
            var repo = new UserRepository(_db);

            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => repo.DeleteAsync(Guid.NewGuid()));
        }

        // ── Includes ─────────────────────────────────────────────────────────

        [Fact]
        public async Task GetByIdAsync_IncludesMusicalGenres()
        {
            _db.ChangeTracker.Clear();

            var user = TestFactories.MakeUser();
            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var rock = await _db.MusicalGenres.FirstAsync(g => g.MusicalGenreName == "Rock");
            var pop = await _db.MusicalGenres.FirstAsync(g => g.MusicalGenreName == "Pop");

            user.AddGenre(rock);
            user.AddGenre(pop);
            await _db.SaveChangesAsync();

            _db.ChangeTracker.Clear();
            var found = await _db.Users
                .Include(u => u.MusicalGenres)
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            Assert.NotNull(found);
            Assert.Equal(2, found!.MusicalGenres.Count);
            Assert.Contains(found.MusicalGenres, g => g.MusicalGenreName == "Rock");
            Assert.Contains(found.MusicalGenres, g => g.MusicalGenreName == "Pop");
        }
    }
}
