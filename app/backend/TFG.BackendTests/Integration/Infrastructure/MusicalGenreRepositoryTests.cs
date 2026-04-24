using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public class MusicalGenreRepositoryTests : RepositoryTestBase
    {
        [Fact]
        public async Task GetAllAsync_ReturnsSeedGenres()
        {
            var repo = new MusicalGenreRepository(_db);
            var genres = await repo.GetAllAsync();
            Assert.Equal(6, genres.Count()); // IntegrationFactory creates 5 genres
        }

        [Fact]
        public async Task GetAllAsync_ContainsExpectedNames()
        {
            var repo = new MusicalGenreRepository(_db);
            var names = (await repo.GetAllAsync())
                            .Select(g => g.NameEs)
                            .ToHashSet();

            Assert.Contains("Rock", names);
            Assert.Contains("Pop", names);
            Assert.Contains("Jazz", names);
            Assert.Contains("Flamenco", names);
            Assert.Contains("Classical", names);
            Assert.Contains("Electronic", names);
        }

        [Fact]
        public async Task GetByNamesAsync_KnownNames_ReturnsOnlyMatches()
        {
            var repo = new MusicalGenreRepository(_db);
            var result = await repo.GetByIdsAsync(new[] { 1, 3 });

            Assert.Equal(2, result.Count());
            Assert.All(result, g =>
                Assert.Contains(g.NameEs, new[] { "Rock", "Jazz" }));
        }

        [Fact]
        public async Task GetByNamesAsync_NoMatch_ReturnsEmpty()
        {
            var repo = new MusicalGenreRepository(_db);
            var result = await repo.GetByIdsAsync(new[] { 98, 99 });
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetByNamesAsync_PartialMatch_ReturnsOnlyFound()
        {
            var repo = new MusicalGenreRepository(_db);
            var result = await repo.GetByIdsAsync(new[] { 1, 102 });

            Assert.Single(result);
            Assert.Equal("Rock", result.Single().NameEs);
        }
    }
}
