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

namespace TFG.BackendTests.Unit.Application.UseCases
{
    public class DeleteUserUseCaseTests
    {
        [Fact]
        public async Task ExecuteAsync_ExistingUser_CallsDeleteAsync()
        {
            var userId = Guid.NewGuid();
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(userId))
                    .ReturnsAsync(TestFactories.MakeUser(userId));

            await new DeleteUserUseCase(userRepo.Object).ExecuteAsync(userId);

            userRepo.Verify(r => r.DeleteAsync(userId), Times.Once);
        }

        [Fact]
        public async Task ExecuteAsync_MissingUser_ThrowsNotFound()
        {
            var userRepo = new Mock<IUserRepository>();
            userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
                    .ReturnsAsync((User?)null);

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new DeleteUserUseCase(userRepo.Object).ExecuteAsync(Guid.NewGuid()));

            Assert.Equal(404, ex.StatusCode);
        }
    }
}
