using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.UseCases;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class CreateUserUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_ValidRequest_ReturnsNonEmptyId()
        {
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(new[] { new MusicalGenre(1, "Rock", "Rock") });

            var result = await new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                .ExecuteAsync(new() { PreferredLanguage = "es", MusicalGenres = new() { "Rock" } });

            Assert.NotEqual(Guid.Empty, result.Id);
        }

        [Fact]
        public async Task ExecuteAsync_CallsAddAsync()
        {
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(new[] { new MusicalGenre(1, "Rock", "Rock") });

            await new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                .ExecuteAsync(new() { PreferredLanguage = "es", MusicalGenres = new() { "Rock" } });

            userRepo.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_EmptyGenres_StillCreatesUser()
        {
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(Array.Empty<MusicalGenre>());

            var result = await new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                .ExecuteAsync(new() { PreferredLanguage = "en", MusicalGenres = new() });

            Assert.NotEqual(Guid.Empty, result.Id);
        }

        [Fact]
        public async Task ExecuteAsync_InvalidGenre_ThrowsBadRequest()
        {
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(Array.Empty<MusicalGenre>());

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                    .ExecuteAsync(new()
                    {
                        PreferredLanguage = "es",
                        MusicalGenres = new() { "NonExistent" }
                    }));

            Assert.Equal(400, ex.StatusCode);
            Assert.Equal("INVALID_MUSICAL_GENRES", ex.ErrorCode);
        }

        [Fact]
        public async Task ExecuteAsync_InvalidLanguage_ThrowsBadRequest()
        {
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(Array.Empty<MusicalGenre>());

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                    .ExecuteAsync(new()
                    {
                        PreferredLanguage = "xx",
                        MusicalGenres = new()
                    }));

            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_PartialGenreMatch_ThrowsBadRequest()
        {
            // Request has 2 genres but only 1 found in DB
            var userRepo = new Mock<IUserRepository>();
            var genreRepo = new Mock<IMusicalGenreRepository>();
            genreRepo.Setup(r => r.GetByNamesAsync(It.IsAny<IEnumerable<string>>()))
                     .ReturnsAsync(new[] { new MusicalGenre(1, "Rock", "Rock") }); // only 1 found

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CreateUserUseCase(userRepo.Object, genreRepo.Object)
                    .ExecuteAsync(new()
                    {
                        PreferredLanguage = "es",
                        MusicalGenres = new() { "Rock", "DoesNotExist" }
                    }));

            Assert.Equal(400, ex.StatusCode);
        }
    }

}
