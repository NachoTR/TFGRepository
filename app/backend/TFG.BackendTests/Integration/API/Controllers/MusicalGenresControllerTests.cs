using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace TFG.BackendTests.Integration.API.Controllers
{
    public class MusicalGenresIntegrationTests : IClassFixture<ApiFactory>
    {
        private readonly HttpClient _client;

        public MusicalGenresIntegrationTests(ApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetAllGenres_ShouldReturn200()
        {
            var response = await _client.GetAsync("/api/v1/musical-genres");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
