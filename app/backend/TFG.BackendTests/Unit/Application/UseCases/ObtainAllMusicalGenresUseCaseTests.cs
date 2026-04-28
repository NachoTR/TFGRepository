using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.UseCases;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class ObtainAllMusicalGenresUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_ReturnsSortedGenreNames()
        {
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetAllAsync())
                     .ReturnsAsync(new[]
                     {
                         new MusicalGenre(3, "Rock", "Rock", "Rock"),
                         new MusicalGenre(1, "Flamenco", "Flamenco", "Flamenco"),
                         new MusicalGenre(2, "Jazz", "Jazz", "Jazz"),
                     });

            var result = await new ObtainAllMusicalGenresUseCase(genreRepo.Object).ExecuteAsync();

            Assert.Equal(new[] { "Rock", "Flamenco", "Jazz" }, result.MusicalGenres.Select(g => g.NameEs).ToArray());
        }

        [Fact]
        public async Task ExecuteAsync_EmptyRepo_ReturnsEmptyList()
        {
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(Array.Empty<MusicalGenre>());

            var result = await new ObtainAllMusicalGenresUseCase(genreRepo.Object).ExecuteAsync();

            Assert.Empty(result.MusicalGenres);
        }
    }
}
