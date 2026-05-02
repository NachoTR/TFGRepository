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

            var result = await new CreateUserUseCase(userRepo.Object)
                .ExecuteAsync(new() { PreferredLanguage = "es" });

            Assert.NotEqual(Guid.Empty, result.Id);
        }

        [Fact]
        public async Task ExecuteAsync_CallsAddAsync()
        {
            var userRepo = new Mock<IUserRepository>();
  
            await new CreateUserUseCase(userRepo.Object)
                .ExecuteAsync(new() { PreferredLanguage = "es" });

            userRepo.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        }

      
        [Fact]
        public async Task ExecuteAsync_InvalidLanguage_ThrowsBadRequest()
        {
            var userRepo = new Mock<IUserRepository>();

            var ex = await Assert.ThrowsAsync<HttpException>(() =>
                new CreateUserUseCase(userRepo.Object)
                    .ExecuteAsync(new()
                    {
                        PreferredLanguage = "xx"
                    }));

            Assert.Equal(400, ex.StatusCode);
        }

    }

}
