using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs;
using TFG.Application.Exceptions;
using TFG.Application.UseCases;
using TFG.BackendTests.Common;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class FindUserByIdUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_ExistingUser_ReturnsDtoWithSameId()
        {
            var userId = Guid.NewGuid();
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            var result = await new FindUserByIdUseCase(userRepo.Object).ExecuteAsync(userId);

            Assert.Equal(userId, result.Id);
        }

        [Fact]
        public async Task ExecuteAsync_MissingUser_ThrowsNotFound()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new FindUserByIdUseCase(userRepo.Object).ExecuteAsync(Guid.NewGuid()));

            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_UserWithGenres_ReturnsMappedGenreNames()
        {
            var userId = Guid.NewGuid();
            var user = TestFactories.MakeUser(userId);
            user.AddMultipleGenres(new[] { new MusicalGenre(1, "Rock", "Rock", "Rock"), new MusicalGenre(2, "Pop", "Pop", "Pop") });

            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);

            var result = await new FindUserByIdUseCase(userRepo.Object).ExecuteAsync(userId);

            Assert.Contains("Rock", result.MusicalGenres.Select(g => g.NameEs));
            Assert.Contains("Pop", result.MusicalGenres.Select(g => g.NameEs));
        }
    }
}
