using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Repositories;
using TFG.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace TFG.BackendTests.Integration.Infrastructure
{
    public class PredictionLogRepositoryTests : RepositoryTestBase
    {
        private static readonly Guid U1 = TestFactories.StandardUserIds[0];
        private static readonly Guid U2 = TestFactories.StandardUserIds[1];
        private const PredictionAlgorithm Algo = PredictionAlgorithm.Svd_k2;

        // ── Add ───────────────────────────────────────────────────────────────

        [Fact]
        public async Task AddAsync_PersistsLog()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));
            Assert.Equal(1, _db.PredictionLogs.Count());
        }

        [Fact]
        public async Task AddAsync_MultipleLogsForSameUser_AllPersisted()
        {
            var repo = new PredictionLogRepository(_db);

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));
            await repo.AddAsync(TestFactories.MakeLog(U1, 2, Algo));

            Assert.Equal(2, _db.PredictionLogs.Count());
        }

        // ── GetByAlgorithmAsync ───────────────────────────────────────────────

        [Fact]
        public async Task GetByAlgorithmAsync_ReturnsOnlyMatchingAlgorithm()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, PredictionAlgorithm.FunkSvd));

            var result = await repo.GetByAlgorithmAsync(Algo);

            Assert.Single(result);
            Assert.Equal(U1, result.Single().UserId);
        }

        [Fact]
        public async Task GetByAlgorithmAsync_BeforeFilter_ExcludesLogsAfterCutoff()
        {
            var repo = new PredictionLogRepository(_db);
            var cutoff = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: cutoff.AddDays(-1)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: cutoff.AddDays(+1)));

            var result = await repo.GetByAlgorithmAsync(Algo, before: cutoff);

            Assert.Single(result);
            Assert.Equal(U1, result.Single().UserId);
        }

        [Fact]
        public async Task GetByAlgorithmAsync_MaxUsers_CapsDistinctUsers()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: now.AddHours(-1)));

            var result = await repo.GetByAlgorithmAsync(Algo, maxUsers: 1);

            Assert.All(result, l => Assert.Equal(U1, l.UserId));
        }

        // ── GetBySurveyAndAlgorithmAsync ──────────────────────────────────────

        [Fact]
        public async Task GetBySurveyAndAlgorithmAsync_FiltersBySurveyId()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));
            await repo.AddAsync(TestFactories.MakeLog(U1, 2, Algo));

            var result = await repo.GetBySurveyAndAlgorithmAsync(1, Algo);

            Assert.Single(result);
            Assert.Equal(1, result.Single().SurveyId);
        }

        [Fact]
        public async Task GetBySurveyAndAlgorithmAsync_NoMatch_ReturnsEmpty()
        {
            var repo = new PredictionLogRepository(_db);
            Assert.Empty(await repo.GetBySurveyAndAlgorithmAsync(999, Algo));
        }

        // ── GetAverageMaeAsync ────────────────────────────────────────────────

        [Fact]
        public async Task GetAverageMaeAsync_TwoLogs_ReturnsCorrectAverage()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, mae: 0.0));

            var avg = await repo.GetAverageMaeAsync(1, Algo);

            Assert.Equal(0.5, avg!.Value, 5);
        }

        [Fact]
        public async Task GetAverageMaeAsync_NoLogs_ReturnsNull()
        {
            var repo = new PredictionLogRepository(_db);
            Assert.Null(await repo.GetAverageMaeAsync(999, Algo));
        }

        [Fact]
        public async Task GetAverageMaeAsync_IgnoresOtherSurveyAndAlgorithm()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0));
            await repo.AddAsync(TestFactories.MakeLog(U2, 2, Algo, mae: 9.0));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, PredictionAlgorithm.RankNet, mae: 9.0));

            var avg = await repo.GetAverageMaeAsync(1, Algo);

            Assert.Equal(1.0, avg!.Value, 5);
        }

        // ── GetLatestPerUserSurveyAsync ───────────────────────────────────────

        [Fact]
        public async Task GetLatestPerUserSurveyAsync_KeepsNewestPerUserSurveyPair()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.5, timestamp: now.AddHours(-1)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, mae: 0.8, timestamp: now));

            var result = (await repo.GetLatestPerUserSurveyAsync(Algo)).ToList();

            Assert.Equal(2, result.Count);
            Assert.Equal(0.5, result.Single(l => l.UserId == U1).Mae, 5);
        }

        [Fact]
        public async Task GetLatestPerUserSurveyAsync_BeforeFilter_ExcludesLaterLogs()
        {
            var repo = new PredictionLogRepository(_db);
            var cutoff = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: cutoff.AddDays(-1)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: cutoff.AddDays(+1)));

            var result = await repo.GetLatestPerUserSurveyAsync(Algo, before: cutoff);

            Assert.Single(result);
        }

        [Fact]
        public async Task GetLatestPerUserSurveyAsync_MaxUsers_LimitsDistinctUsers()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: now.AddHours(-1)));

            var result = await repo.GetLatestPerUserSurveyAsync(Algo, maxUsers: 1);

            Assert.Single(result);
            Assert.Equal(U1, result.Single().UserId);
        }

        [Fact]
        public async Task GetLatestPerUserSurveyAsync_NoLogs_ReturnsEmpty()
        {
            var repo = new PredictionLogRepository(_db);
            Assert.Empty(await repo.GetLatestPerUserSurveyAsync(Algo));
        }

        // ── GetLatestPerUserForSurveyAsync ────────────────────────────────────

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_FiltersToRequestedSurvey()
        {
            var repo = new PredictionLogRepository(_db);
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));
            await repo.AddAsync(TestFactories.MakeLog(U1, 2, Algo));

            var result = await repo.GetLatestPerUserForSurveyAsync(1);

            Assert.All(result, l => Assert.Equal(1, l.SurveyId));
        }

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ReturnsLatestPerUserAndAlgorithm()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.2, timestamp: now.AddHours(-1)));

            var result = (await repo.GetLatestPerUserForSurveyAsync(1)).ToList();

            Assert.Single(result);
            Assert.Equal(0.2, result.Single().Mae, 5);
        }

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ThreeAlgorithms_ReturnsOnePerAlgo()
        {
            var repo = new PredictionLogRepository(_db);

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.FunkSvd));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.RankNet));

            var result = await repo.GetLatestPerUserForSurveyAsync(1);

            Assert.Equal(3, result.Count());
        }

        // ── GetLatestAsync ────────────────────────────────────────────────────

        [Fact]
        public async Task GetLatestAsync_ReturnsNewestLogForTriple()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.3, timestamp: now.AddHours(-1)));

            var result = await repo.GetLatestAsync(U1, 1, Algo);

            Assert.Equal(0.3, result!.Mae, 5);
        }

        // ── ExcludeFirstSurveyPerUser (GetLatestPerUserForSurveyAsync) ─────────────

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ExcludeFalse_ReturnsAll()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: now.AddHours(-1)));

            var result = await repo.GetLatestPerUserForSurveyAsync(1,
                excludeFirstSurveyPerUser: false);

            Assert.Equal(2, result.Count());
        }

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ExcludeTrue_ColdUserExcluded()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;
      
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, timestamp: now.AddHours(-3)));

            await repo.AddAsync(TestFactories.MakeLog(U2, 2, Algo, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, timestamp: now.AddHours(-1)));

            var result = (await repo.GetLatestPerUserForSurveyAsync(1,
                excludeFirstSurveyPerUser: true)).ToList();

            Assert.Single(result);
            Assert.Equal(U2, result.Single().UserId);
        }

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ExcludeTrue_MultipleAlgorithms_AllExcluded()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2, timestamp: now));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.FunkSvd, timestamp: now));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, PredictionAlgorithm.RankNet, timestamp: now));

            var result = await repo.GetLatestPerUserForSurveyAsync(1,
                excludeFirstSurveyPerUser: true);

            Assert.Empty(result);
        }

        [Fact]
        public async Task GetLatestPerUserForSurveyAsync_ExcludeTrue_WarmUser_ReturnsLatest()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 2, Algo, timestamp: now.AddHours(-3)));

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 1.0, timestamp: now.AddHours(-2)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.3, timestamp: now.AddHours(-1)));

            var result = (await repo.GetLatestPerUserForSurveyAsync(1,
                excludeFirstSurveyPerUser: true)).ToList();

            Assert.Single(result);
            Assert.Equal(0.3, result.Single().Mae, 5);
        }


        // ── ExcludeFirstSurveyPerUser (GetAverageMaeAsync) ─────────────────────────

        [Fact]
        public async Task GetAverageMaeAsync_ExcludeFalse_IncludesColdStart()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.1, timestamp: now.AddHours(-3)));

            await repo.AddAsync(TestFactories.MakeLog(U2, 2, Algo, timestamp: now.AddHours(-4)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, mae: 1.0, timestamp: now.AddHours(-1)));

            var withCold = await repo.GetAverageMaeAsync(1, Algo,
                excludeFirstSurveyPerUser: false);

            var withoutCold = await repo.GetAverageMaeAsync(1, Algo,
                excludeFirstSurveyPerUser: true);

            Assert.True(withCold < withoutCold);
        }

        [Fact]
        public async Task GetAverageMaeAsync_ExcludeTrue_OnlyColdStart_ReturnsNull()
        {
            var repo = new PredictionLogRepository(_db);

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo));

            var result = await repo.GetAverageMaeAsync(1, Algo,
                excludeFirstSurveyPerUser: true);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetAverageMaeAsync_ExcludeTrue_MixedUsers_OnlyWarmUsed()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 1, Algo, mae: 0.1, timestamp: now.AddHours(-3)));

            await repo.AddAsync(TestFactories.MakeLog(U2, 2, Algo, timestamp: now.AddHours(-4)));
            await repo.AddAsync(TestFactories.MakeLog(U2, 1, Algo, mae: 0.9, timestamp: now.AddHours(-1)));

            var result = await repo.GetAverageMaeAsync(1, Algo,
                excludeFirstSurveyPerUser: true);

            Assert.Equal(0.9, result!.Value, 5);
        }

        [Fact]
        public async Task GetAverageMaeAsync_ExcludeTrue_RepeatedFirstSurvey_ReturnsNull()
        {
            var repo = new PredictionLogRepository(_db);
            var now = DateTime.UtcNow;

            await repo.AddAsync(TestFactories.MakeLog(U1, 3, Algo, mae: 0.2, timestamp: now.AddHours(-5)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 3, Algo, mae: 0.3, timestamp: now.AddHours(-4)));
            await repo.AddAsync(TestFactories.MakeLog(U1, 3, Algo, mae: 0.4, timestamp: now.AddHours(-3)));

            var result = await repo.GetAverageMaeAsync(3, Algo,
                excludeFirstSurveyPerUser: true);

            Assert.Null(result);
        }
    }
}
