using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.API.Controllers;
using TFG.BackendTests.Common.API.Fakes.UseCases;

namespace TFG.BackendTests.Unit.API.Controllers
{
    public class MusicalGenresControllerTests
    {
        [Fact]
        public async Task GetAll_ShouldReturnOk()
        {
            var controller = new MusicalGenresController(new FakeObtainAllMusicalGenresUseCase());

            var result = await controller.GetAll();

            var ok = Assert.IsType<OkObjectResult>(result);
        }
    }
}
