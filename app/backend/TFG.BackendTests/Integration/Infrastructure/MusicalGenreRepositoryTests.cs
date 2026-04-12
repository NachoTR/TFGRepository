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
                            .Select(g => g.MusicalGenreName)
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
            var result = await repo.GetByNamesAsync(new[] { "Rock", "Jazz" });

            Assert.Equal(2, result.Count());
            Assert.All(result, g =>
                Assert.Contains(g.MusicalGenreName, new[] { "Rock", "Jazz" }));
        }

        [Fact]
        public async Task GetByNamesAsync_NoMatch_ReturnsEmpty()
        {
            var repo = new MusicalGenreRepository(_db);
            var result = await repo.GetByNamesAsync(new[] { "Metal", "Reggaeton" });
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetByNamesAsync_PartialMatch_ReturnsOnlyFound()
        {
            var repo = new MusicalGenreRepository(_db);
            var result = await repo.GetByNamesAsync(new[] { "Rock", "DoesNotExist" });

            Assert.Single(result);
            Assert.Equal("Rock", result.Single().MusicalGenreName);
        }
    }
}
