using MathNet.Numerics;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Services;
using TFG.BackendTests.Common;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.BackendTests.Unit.Application.Services
{
    public class BestRoomServiceTests
    {
        private static readonly Guid U1 = TestFactories.StandardUserIds[0];
        private static readonly Guid U2 = TestFactories.StandardUserIds[1];
        private static readonly Guid U3 = TestFactories.StandardUserIds[2];
        private static readonly Guid U4 = TestFactories.StandardUserIds[3];

        // We need actual Room and Audio entities since BestRoomService reads Room from Audio.Room
        // We will use lightweight stubs built via the domain constructors.
        private static Survey BuildSurveyWithRooms(int surveyId, int genreId = 1, string genreName = "Genre1")
        {
            var survey = TestFactories.MakeSurvey(surveyId, $"Survey {surveyId}", genreId, genreName);

            // Build 4 rooms and audios
            var rooms = TestFactories.CreateRoomsFromInfo();

            // Assign audios
            foreach (var room in rooms)
            {
                var audio = new Audio(
                    surveyId * 10 + room.Id, 
                    survey.Id,
                    $"audio{room.Id}.wav",
                    room.Id);

                audio.SetRoom(room);
                audio.SetSurvey(survey);
                survey.AddAudio(audio);
            }

            return survey;
        }

        private static (
            Mock<IPredictionLogRepository>,
            Mock<ISurveyRepository>,
            Mock<IUserSurveyRepository>,
            BestRoomService) Build(
            IEnumerable<PredictionLog> logs,
            IEnumerable<Survey> surveys,
            IEnumerable<UserSurveyRanking> rankings)
        {
            var predictionLogRepository = new Mock<IPredictionLogRepository>();
            var surveyRepository = new Mock<ISurveyRepository>();
            var userSurveyRepository = new Mock<IUserSurveyRepository>();

            predictionLogRepository.Setup(r => r.GetLatestPerUserSurveyAsync(
              It.IsAny<PredictionAlgorithm>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<bool>()))
            .ReturnsAsync((PredictionAlgorithm algo, DateTime? before, int? max, bool excludeFirst) =>
            {
               var filtered = logs.Where(l => l.Algorithm == algo);
               if (before.HasValue)
                   filtered = filtered.Where(l => l.Timestamp < before.Value);
               return filtered;
            });

            predictionLogRepository.Setup(r => r.GetBySurveyAndAlgorithmAsync(
               It.IsAny<int>(), It.IsAny<PredictionAlgorithm>(), It.IsAny<DateTime?>(), It.IsAny<int?>()))
            .ReturnsAsync((int surveyId, PredictionAlgorithm algo, DateTime? before, int? max) =>
            {
                var filtered = logs.Where(l => l.SurveyId == surveyId && l.Algorithm == algo);
                if (before.HasValue)
                    filtered = filtered.Where(l => l.Timestamp < before.Value);
                return filtered;
            });

            surveyRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(surveys);
            userSurveyRepository.Setup(r => r.GetAllRankingsAsync()).ReturnsAsync(rankings);

            return (predictionLogRepository, surveyRepository, userSurveyRepository,
                    new BestRoomService(predictionLogRepository.Object, surveyRepository.Object, userSurveyRepository.Object));
        }

        [Fact]
        public async Task GenerateGlobalAsync_NullGenre_IncludesAllSurveys()
        {
            var s1 = BuildSurveyWithRooms(1);
            var s2 = BuildSurveyWithRooms(2);

            var (_, _, _, svc) = Build(
                new[] { TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2) },
                new[] { s1, s2 },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateGlobalAsync(null, null, null);

            Assert.Equal("ALL genres", result.Label);
            Assert.Equal(2, result.SurveysIncluded);
        }

        [Fact]
        public async Task GenerateSurveyAsync_UnknownSurvey_ReturnsNull()
        {
            var predictionLogRepository = new Mock<IPredictionLogRepository>();
            var surveyRepository = new Mock<ISurveyRepository>();
            var userSurveyRepository = new Mock<IUserSurveyRepository>();

            surveyRepository.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Survey?)null);

            var svc = new BestRoomService(predictionLogRepository.Object, surveyRepository.Object, userSurveyRepository.Object);

            var result = await svc.GenerateSurveyAsync(999, null, null);

            Assert.Null(result);
        }

        [Fact]
        public async Task GenerateGlobalAsync_LabelReflectsGenre()
        {
            var s1 = BuildSurveyWithRooms(1, genreId: 4, genreName: "Flamenco");

            var (_, _, _, svc) = Build(
                new[] { TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2) },
                new[] { s1 },
                Array.Empty<UserSurveyRanking>());

            var result = await svc.GenerateGlobalAsync("Rock", null, null);

            // No surveys match "Rock" (all are genre 4 = Flamenco)
            Assert.Equal("Rock", result.Label);
            Assert.Equal(0, result.SurveysIncluded);
        }

        [Fact]
        public async Task GenerateSurveyAsync_FourRoomsOrderedByAvgRankDescending()
        {
            var survey = BuildSurveyWithRooms(1);
            var userIds = new[] { U1, U2, U3, U4 };

            // Rankings: Room4 > Room3 > Room2 > Room1
            var rankings = TestFactories.CreateStandardConsistentRankings(survey.Id, userIds)
              .ToUserSurveyRankings();

            var logs = new[]
            {
                TestFactories.MakeLog(U1, 1, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U2, 1, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U3, 1, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U4, 1, PredictionAlgorithm.Svd_k2)
            };

            var (_, surveyRepository, _, svc) = Build(logs, new[] { survey }, rankings);
            surveyRepository.Setup(r => r.GetByIdAsync(survey.Id)).ReturnsAsync(survey);

            var result = await svc.GenerateSurveyAsync(survey.Id, null, null);

            Assert.NotNull(result);
            Assert.Equal(4, result!.Rooms.Count);

            // Assert rooms ordered by AvgRank descending
            var orderedRoomIds = result.Rooms.Select(r => r.RoomName).ToList();
            Assert.Equal(new[] { "Teatro", "Parainfo", "Torrent", "Lonja" }, orderedRoomIds);
        }

        [Fact]
        public async Task GenerateSurveyAsync_Top1PctIsCorrect()
        {
            // Arrange
            var survey = BuildSurveyWithRooms(2);
            var audioIdTeatro = TestFactories.GetAudioIdForRoom(2, 1);
            var audioIdParainfo = TestFactories.GetAudioIdForRoom(2, 2);
            var audioIdTorrent = TestFactories.GetAudioIdForRoom(2, 3);
            var audioIdLonja = TestFactories.GetAudioIdForRoom(2, 4);

            // Create realistic rankings where each user ranks all 4 rooms with unique positions (1-4)
            // User 1: Prefers Lonja(worst) < Torrent < Parainfo < Teatro(best)
            // User 2: Prefers Lonja(worst) < Parainfo < Torrent < Teatro(best)
            // User 3: Prefers Torrent(worst) < Lonja < Teatro < Parainfo(best)
            // User 4: Prefers Parainfo(worst) < Lonja < Torrent < Teatro(best)
            var rankings = new List<UserSurveyRanking>
            {
                // User 1: Lonja(4), Torrent(3), Parainfo(2), Teatro(1)
                new(U1, 2, audioIdLonja, 4),
                new(U1, 2, audioIdTorrent, 3),
                new(U1, 2, audioIdParainfo, 2),
                new(U1, 2, audioIdTeatro, 1),
        
                // User 2: Lonja(4), Parainfo(3), Torrent(2), Teatro(1)
                new(U2, 2, audioIdLonja, 4),
                new(U2, 2, audioIdParainfo, 3),
                new(U2, 2, audioIdTorrent, 2),
                new(U2, 2, audioIdTeatro, 1),
        
                // User 3: Torrent(4), Lonja(3), Teatro(2), Parainfo(1)
                new(U3, 2, audioIdTorrent, 4),
                new(U3, 2, audioIdLonja, 3),
                new(U3, 2, audioIdTeatro, 2),
                new(U3, 2, audioIdParainfo, 1),
        
                // User 4: Parainfo(4), Lonja(3), Torrent(2), Teatro(1)
                new(U4, 2, audioIdParainfo, 4),
                new(U4, 2, audioIdLonja, 3),
                new(U4, 2, audioIdTorrent, 2),
                new(U4, 2, audioIdTeatro, 1)
            };

            var logs = new[]
            {
                TestFactories.MakeLog(U1, 2, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U2, 2, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U3, 2, PredictionAlgorithm.Svd_k2),
                TestFactories.MakeLog(U4, 2, PredictionAlgorithm.Svd_k2)
            };

            var (_, surveyRepository, _, svc) = Build(logs, new[] { survey }, rankings);
            surveyRepository.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(survey);

            // Act
            var result = await svc.GenerateSurveyAsync(2, null, null);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(4, result!.Rooms.Count);

            // Calculate expected values (converted domain rankings to model rankings for Avg and Top1):
            // Teatro:   ranks [4,4,3,4] → Avg = 15/4 = 3.75, Top1 = 3/4 = 75%
            // Parainfo: ranks [3,2,4,1] → Avg = 10/4 = 2.5, Top1 = 1/4 = 25%
            // Torrent: ranks [2,3,1,3] → Avg = 9/4 = 2.25, Top1 = 0/4 = 0%
            // Lonja:  ranks [1,1,2,2] → Avg = 6/4 = 1.5, Top1 = 0/4 = 0%
            var teatro = result.Rooms.Single(r => r.RoomName == "Teatro");
            Assert.Equal(3.75, teatro.AvgRank);
            Assert.Equal(75, teatro.Top1Pct);
            Assert.Equal(4, teatro.Votes);

            var parainfo = result.Rooms.Single(r => r.RoomName == "Parainfo");
            Assert.Equal(2.5, parainfo.AvgRank);
            Assert.Equal(25, parainfo.Top1Pct);
            Assert.Equal(4, parainfo.Votes);

            var torrent = result.Rooms.Single(r => r.RoomName == "Torrent");
            Assert.Equal(2.25, torrent.AvgRank);
            Assert.Equal(0, torrent.Top1Pct);
            Assert.Equal(4, torrent.Votes);

            var lonja = result.Rooms.Single(r => r.RoomName == "Lonja");
            Assert.Equal(1.5, lonja.AvgRank);
            Assert.Equal(0, lonja.Top1Pct);
            Assert.Equal(4, lonja.Votes);

            // Verify order by AvgRank descending: Teatro(3.75) > Parainfo(2.5) > Torrent(2.25) > Lonja(1.5)
            var orderedRoomIds = result.Rooms.Select(r => r.RoomName).ToList();
            Assert.Equal(new[] { "Teatro", "Parainfo", "Torrent", "Lonja" }, orderedRoomIds);
        }

        [Fact]
        public async Task GenerateSurveyAsync_MaxUsersLimitsEligibleUsers()
        {
            // Arrange
            var survey = BuildSurveyWithRooms(3);

            var audioIdLonja = TestFactories.GetAudioIdForRoom(3, 4);

            var rankings = new List<UserSurveyRanking>
            {
                new(U1,3,audioIdLonja, 4),
                new(U2,3,audioIdLonja, 3),
                new(U3,3,audioIdLonja ,2)
            };

            var logs = new[]
            {
                TestFactories.MakeLog(U1,3,PredictionAlgorithm.Svd_k2,timestamp: new DateTime(2023,1,1)),
                TestFactories.MakeLog(U2,3,PredictionAlgorithm.Svd_k2,timestamp : new DateTime(2023,1,2)),
                TestFactories.MakeLog(U3,3,PredictionAlgorithm.Svd_k2,timestamp : new DateTime(2023,1,3))
            };

            var (_, surveyRepository, _, svc) = Build(logs, new[] { survey }, rankings);
            surveyRepository.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(survey);

            var result = await svc.GenerateSurveyAsync(3, null, maxUsers: 2);

            Assert.NotNull(result);
            Assert.Equal(2, result!.ActualUsers);

            var expectedAvg = (1 + 2) / 2.0;
            Assert.Equal(expectedAvg, result.Rooms.Single(r => r.RoomName == "Lonja").AvgRank);
        }

        [Fact]
        public async Task GenerateSurveyAsync_BeforeDateFiltersLogs()
        {
            var survey = BuildSurveyWithRooms(4);
            var audioIdLonja = TestFactories.GetAudioIdForRoom(4, 4);

            var rankings = new List<UserSurveyRanking>
            {
                new(U1,4,audioIdLonja,1),
                new(U2,4,audioIdLonja,2)
            };

            var log1 = TestFactories.MakeLog(U1, 4, PredictionAlgorithm.Svd_k2, timestamp: new DateTime(2023, 1, 1));
            var log2 = TestFactories.MakeLog(U2, 4, PredictionAlgorithm.Svd_k2, timestamp: new DateTime(2024, 1, 1));

            var (_, surveyRepository, _, svc) = Build(new[] { log1, log2 }, new[] { survey }, rankings);
            surveyRepository.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(survey);

            var result = await svc.GenerateSurveyAsync(4, new DateTime(2024, 1, 1), null);

            Assert.NotNull(result);
            Assert.Single(result!.Rooms);
            Assert.Equal(4, result.Rooms.Single(r => r.RoomName == "Lonja").AvgRank);
        }

    }
}
