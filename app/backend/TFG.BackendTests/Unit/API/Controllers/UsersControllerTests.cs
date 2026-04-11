using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.API.Controllers;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.BackendTests.Common.API.Fakes.UseCases;
using TFG.BackendTests.Common.API.Fakes.UseCases.Surveys;

namespace TFG.BackendTests.Unit.API.Controllers
{
    public class UsersControllerTests
    {

        private UsersController CreateController()
        {
            return new UsersController(
                new FakeCreateUserUseCase(),
                new FakeFindUserByIdUseCase(),
                new FakeUpdateUserUseCase(),
                new FakeDeleteUserUseCase()
            );
        }

        [Fact]
        public async Task Create_ShouldReturn201()
        {
            var controller = CreateController();

            var result = await controller.Create(new CreateUserRequest { PreferredLanguage = "es", MusicalGenres = { "Rock", "Pop"} });

            var created = Assert.IsType<CreatedAtActionResult>(result);
            Assert.Equal(201, created.StatusCode);
        }

        [Fact]
        public async Task GetById_ShouldReturnOk()
        {
            var controller = CreateController();

            var result = await controller.GetById(Guid.NewGuid().ToString());

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetById_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
                controller.GetById("invalid")
            );
        }

        [Fact]
        public async Task Update_ShouldReturnNoContent()
        {
            var controller = CreateController();

            var result = await controller.Update(Guid.NewGuid().ToString(), new UpdateUserRequest());

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task Update_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
                controller.Update("invalid", new UpdateUserRequest())
            );
        }

        [Fact]
        public async Task Delete_ShouldReturnNoContent()
        {
            var controller = CreateController();

            var result = await controller.Delete(Guid.NewGuid().ToString());

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task Delete_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
                controller.Delete("invalid")
            );
        }
    }
}
