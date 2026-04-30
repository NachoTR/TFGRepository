using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TFG.Infrastructure.Persistence;

namespace TFG.BackendTests.Integration.API.Controllers
{
    public class UsersControllerTests : IntegrationTestBase, IClassFixture<IntegrationFactory>
    {
        private readonly HttpClient _client;

        public UsersControllerTests(IntegrationFactory factory) : base(factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task CreateUser_ShouldReturn201()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var rockGenre = await db.MusicalGenres.FirstOrDefaultAsync(g => g.NameEs == "Rock");
            if (rockGenre == null)
            {
                rockGenre = new MusicalGenre(0, "Rock", "Rock", "Rock");
                db.MusicalGenres.Add(rockGenre);
                await db.SaveChangesAsync();
            }

            var request = new CreateUserRequest
            {
                PreferredLanguage = "es",
                MusicalGenreIds = rockGenre.Id != 0 ? new List<int> { rockGenre.Id } : new List<int>()
            };

            var response = await _client.PostAsJsonAsync("/api/v1/users", request);

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        [Fact]
        public async Task GetById_ShouldReturnOk()
        {
            var userId = await SeedUser();

            var response = await _client.GetAsync($"/api/v1/users/{userId}");

            if (response.StatusCode != HttpStatusCode.OK)
            {
                var error = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"Error: {error}");
            }

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            await CleanupDatabase();
        }

        [Fact]
        public async Task GetById_InvalidUserId_ShouldThrow()
        {
            var response = await _client.GetAsync("/api/v1/users/invalid");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }


        [Fact]
        public async Task Delete_ShouldReturnNoContent()
        {
            var userId = await SeedUser();

            // Check if user exists before deleting
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userExists = await db.Users.AnyAsync(u => u.Id == userId);

            var response = await _client.DeleteAsync($"/api/v1/users/{userId}");

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await CleanupDatabase();
        }


        [Fact]
        public async Task Delete_InvalidUserId_ShouldThrow()
        {
            var response = await _client.DeleteAsync("/api/v1/users/invalid");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        }


        [Fact]
        public async Task Update_ShouldReturnNoContent()
        {
            var userId = await SeedUser();

            var updateRequest = new UpdateUserRequest
            {
                PreferredLanguage = "en"
            };

            var response = await _client.PatchAsync(
                 $"/api/v1/users/{userId}",
                 JsonContent.Create(updateRequest)
            );

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await CleanupDatabase();
        }


        [Fact]
        public async Task Update_InvalidUserId_ShouldThrow()
        {

            var response = await _client.PatchAsync(
                 $"/api/v1/users/invalid",
                 JsonContent.Create(new UpdateUserRequest { PreferredLanguage = "en" })
            );


            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }


        private async Task<Guid> SeedUser()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var rockGenre = await db.MusicalGenres.FirstOrDefaultAsync(g => g.NameEs == "Rock");
            if (rockGenre == null)
            {
                rockGenre = new MusicalGenre(0, "Rock", "Rock", "Rock");
                db.MusicalGenres.Add(rockGenre);
                await db.SaveChangesAsync();
            }

            var userId = Guid.NewGuid();
            var user = new User(userId, PreferredLanguage.Es);
            user.AddGenre(rockGenre);

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return user.Id;
        }
    }
}
