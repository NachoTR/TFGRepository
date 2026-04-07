using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Json;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Application.DTOs.APIs.Requests;
using Microsoft.EntityFrameworkCore;
using TFG.Infrastructure.Persistence.Entities.Enums;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TFG.Infrastructure.Persistence;

namespace TFG.BackendTests.Integration.API.Controllers
{
    public class SurveysControllerTests : IntegrationTestBase, IClassFixture<ApiFactory>
    {
        private readonly HttpClient _client;

        public SurveysControllerTests(ApiFactory factory) : base(factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task GetNextComparison_ShouldReturnOk()
        {
            var (userId, surveyId) = await Seed();

            var response = await _client.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/next-comparison", userId.ToString());

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            await CleanupDatabase();
        }

        [Fact]
        public async Task RecordChoice_ShouldReturnOk()
        {
            var (userId, surveyId) = await Seed();

            // Get first comparison to start the survey
            var nextResponse = await _client.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/next-comparison", userId.ToString());
            Assert.Equal(HttpStatusCode.OK, nextResponse.StatusCode);

            bool choice = true;

            var userIdString = userId.ToString();

            var response = await _client.PostAsJsonAsync(
                $"/api/v1/surveys/{surveyId}/record-choice",
                new { UserId = userIdString, PreferRight = choice });

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            await CleanupDatabase();
        }

        [Fact]
        public async Task GoBack_ShouldReturnNoContent()
        {
            var (userId, surveyId) = await Seed();

            // Start survey first
            var nextResponse = await _client.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/next-comparison", userId.ToString());
            Assert.Equal(HttpStatusCode.OK, nextResponse.StatusCode);

            var response = await _client.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/go-back", userId.ToString());

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await CleanupDatabase();
        }

        [Fact]
        public async Task CancelProgress_ShouldReturnNoContent()
        {
            var (userId, surveyId) = await Seed();

            // Start survey first
            var nextResponse = await _client.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/next-comparison", userId.ToString());
            Assert.Equal(HttpStatusCode.OK, nextResponse.StatusCode);

            var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/surveys/{surveyId}/progress")
            {
                Content = JsonContent.Create(userId.ToString())
            };

            var response = await _client.SendAsync(request);

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            await CleanupDatabase();

        }

        [Fact]
        public async Task GetUserSurveyStatuses_ShouldReturnOk()
        {
            var (userId,surveyId) = await Seed();

            var response = await _client.GetAsync($"/api/v1/surveys/get-user-survey-statuses/{userId}");

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            await CleanupDatabase();
        }

        [Fact]
        public async Task GetUserSurveyStatuses_InvalidUserId_ShouldThrow()
        {

            var response = await _client.GetAsync($"/api/v1/surveys/get-user-survey-statuses/invalid");

            var content = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            await CleanupDatabase();

        }

        private async Task<(Guid, int)> Seed()
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var userId = Guid.NewGuid();

            var rockGenre = await db.MusicalGenres.FirstOrDefaultAsync(g => g.MusicalGenreName == "Rock");
            if (rockGenre == null)
            {
                rockGenre = new MusicalGenre(0, "Rock");
                db.MusicalGenres.Add(rockGenre);
                await db.SaveChangesAsync();
            }

            var user = new User(userId, Infrastructure.Persistence.Entities.Enums.PreferredLanguage.Es);
            user.AddGenre(rockGenre);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var audio1 = new Audio(0, 0, "test-audio-1.mp3",0);
            var audio2 = new Audio(0, 0, "test-audio-2.mp3",0);
            var audio3 = new Audio(0, 0, "test-audio-3.mp3",0);
            var audio4 = new Audio(0, 0, "test-audio-4.mp3",0);

            db.Audios.AddRange(audio1, audio2, audio3, audio4);
            await db.SaveChangesAsync();

            var survey = new Survey(0, "Test Survey", rockGenre.Id);

            survey.AddAudio(audio1);
            survey.AddAudio(audio2);
            survey.AddAudio(audio3);
            survey.AddAudio(audio4);

            db.Surveys.Add(survey);
            await db.SaveChangesAsync();

            Debug.WriteLine($"Seeded - UserId: {userId}, SurveyId: {survey.Id}, Audios count: {survey.Audios.Count}");

            return (user.Id, survey.Id);
        }
    }
}
