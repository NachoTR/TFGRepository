using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.API.Controllers;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.BackendTests.Common.API.Fakes.UseCases;
using TFG.BackendTests.Common.API.Fakes.UseCases.Surveys;

namespace TFG.BackendTests.Unit.API.Controllers
{
    public class SurveysControllerTests
    {
        private SurveysController CreateController()
        {
            return new SurveysController(
                new FakeGetNextComparisonUseCase(),
                new FakeRecordChoiceUseCase(),
                new FakeGoBackUseCase(),
                new FakeCancelProgressUseCase(),
                new FakeGetUserSurveyStatusesUseCase(),
                new FakeGetSurveyAudioUrlsUseCase()
            );
        }

        [Fact]
        public async Task GetNextComparison_ShouldReturnOk()
        {
            var controller = CreateController();

            var result = await controller.GetNextComparison("1", Guid.NewGuid().ToString());

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetNextComparison_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
               controller.GetNextComparison("1", "invalid")
            );
        }

        [Fact]
        public async Task RecordChoice_ShouldReturnOk()
        {
            var controller = CreateController();

            var result = await controller.RecordChoice("1", new TFG.Application.DTOs.APIs.Requests.RecordChoiceRequest { UserId = Guid.NewGuid().ToString(), PreferRight = true });

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task RecordChoice_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
               controller.RecordChoice("1", new TFG.Application.DTOs.APIs.Requests.RecordChoiceRequest { UserId = "invalid", PreferRight = true })
            );
        }

        [Fact]
        public async Task GoBack_ShouldReturnNoContent()
        {
            var controller = CreateController();

            var result = await controller.GoBack("1", Guid.NewGuid().ToString());

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task GoBack_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
               controller.GoBack("1", "invalid")
            );
        }

        [Fact]
        public async Task CancelProgress_ShouldReturnNoContent()
        {
            var controller = CreateController();

            var result = await controller.CancelProgress("1", Guid.NewGuid().ToString());

            Assert.IsType<NoContentResult>(result);
        }

        [Fact]
        public async Task CancelProgress_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
               controller.CancelProgress("1", "invalid")
            );
        }

        [Fact]
        public async Task GetUserSurveyStatuses_ShouldReturnOk()
        {
            var controller = CreateController();

            var result = await controller.GetUserSurveyStatuses(Guid.NewGuid().ToString());

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task GetUserSurveyStatuses_InvalidUserId_ShouldThrow()
        {
            var controller = CreateController();

            await Assert.ThrowsAsync<HttpException>(() =>
               controller.GetUserSurveyStatuses("invalid")
            );

        }
    }
}
