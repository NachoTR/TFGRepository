using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.UseCases;
using TFG.BackendTests.Common;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class UpdateUserUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_ExistingUser_CallsUpdate()
        {
            var userId = Guid.NewGuid();
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));
            var genreRepo = new Mock<IMusicalGenreRepository>();

            await new UpdateUserUseCase(userRepo.Object, genreRepo.Object)
                .ExecuteAsync(userId, new() { PreferredLanguage = "en" });

            userRepo.Verify(r => r.UpdateAsync(It.IsAny<User>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_MissingUser_ThrowsNotFound()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((User?)null);
            var genreRepo = new Mock<IMusicalGenreRepository>();

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new UpdateUserUseCase(userRepo.Object, genreRepo.Object)
                    .ExecuteAsync(Guid.NewGuid(), new() { PreferredLanguage = "en" }));

            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task ExecuteAsync_NullLanguage_PreservesExistingLanguage()
        {
            var userId = Guid.NewGuid();
            var user = new User(userId, PreferredLanguage.Es);

            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(userId)).ReturnsAsync(user);
            var genreRepo = new Mock<IMusicalGenreRepository>();

            await new UpdateUserUseCase(userRepo.Object, genreRepo.Object)
                .ExecuteAsync(userId, new() { PreferredLanguage = null });

            userRepo.Verify(r => r.UpdateAsync(It.Is<User>(u =>
                u.PreferredLanguage == PreferredLanguage.Es)), Times.Once);
        }
    }
}
