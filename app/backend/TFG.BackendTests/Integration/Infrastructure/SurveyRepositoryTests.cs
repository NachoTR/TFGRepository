using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Exceptions;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public class SurveyRepositoryTests : RepositoryTestBase
    {      

        [Fact]
        public async Task GetAllAsync_ReturnsSeedSurveys()
        {
            var repo = new SurveyRepository(_db);
            var surveys = await repo.GetAllAsync();
            Assert.Equal(2, surveys.Count());
        }

        [Fact]
        public async Task GetByIdAsync_SeedId_ReturnsSurveyWithAudiosAndRooms()
        {
            var repo = new SurveyRepository(_db);
            var survey = await repo.GetByIdAsync(1);

            Assert.NotNull(survey);
            Assert.Equal("Flamenco 1", survey!.TitleEs);
            Assert.NotEmpty(survey.Audios);
            Assert.All(survey.Audios, a => Assert.NotNull(a.Room));
        }

        [Fact]
        public async Task GetByIdAsync_SeedId_IncludesMusicalGenre()
        {
            var repo = new SurveyRepository(_db);
            var survey = await repo.GetByIdAsync(1);

            Assert.NotNull(survey!.MusicalGenre);
            Assert.Equal("Flamenco", survey.MusicalGenre.MusicalGenreName);
        }

        [Fact]
        public async Task GetByIdAsync_UnknownId_ReturnsNull()
        {
            var repo = new SurveyRepository(_db);
            Assert.Null(await repo.GetByIdAsync(999));
        }

        [Fact]
        public async Task GetAllAsync_AllSurveysHaveAudiosWithRooms()
        {
            var repo = new SurveyRepository(_db);
            var surveys = (await repo.GetAllAsync()).ToList();

            Assert.All(surveys, s =>
            {
                Assert.NotEmpty(s.Audios);
                Assert.All(s.Audios, a => Assert.NotNull(a.Room));
            });
        }
    }
}
