using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using TFG.BackendTests.Common.API.Fakes.UseCases.Exceptions;
using Microsoft.EntityFrameworkCore;
using TFG.Infrastructure.Persistence;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Integration.API
{

    public class ErrorIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly HttpClient _client;

        public ErrorIntegrationTests(WebApplicationFactory<Program> factory)
        {
            var customizedFactory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                   
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddDbContext<AppDbContext>(options =>
                        options.UseInMemoryDatabase(Guid.NewGuid().ToString()));

                    services.AddScoped<IFindUserByIdUseCase, ThrowingFindUserUseCase>();
                });
            });

            _client = customizedFactory.CreateClient();
        }

        [Fact]
        public async Task ShouldReturn500_WhenUnhandledException()
        {
            var response = await _client.GetAsync($"/api/v1/users/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        }
    }
}
