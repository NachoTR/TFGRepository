using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using System.Diagnostics;
using TFG.Application.Services;
using TFG.BackendTests.Common;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Commands;

namespace TFG.BackendTests.Unit.Infrastructure.Commands
{
    [Collection("ConsoleCommandTests")]
    [CollectionDefinition("ConsoleCommandTests", DisableParallelization = true)]
    public static class ConsoleCommandTestsHelper
    {
        // Builds a minimal IHost that resolves the four analysis services
        // from a pre-configured IServiceProvider.
        public static IHost BuildCommandRunnerHost()
        {
            var services = new ServiceCollection();

            var defaultLog = TestFactories.MakeLog(
                TestFactories.StandardUserIds[0],
                1,
                PredictionAlgorithm.Svd_k2,
                timestamp: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            // ── PredictionLogRepository mock ──────────────────────────────────
            var logRepo = new Mock<IPredictionLogRepository>();
            logRepo.Setup(r => r.GetLatestPerUserSurveyAsync(
               It.IsAny<PredictionAlgorithm>(), It.IsAny<DateTime?>(), It.IsAny<int?>(), It.IsAny<bool>()))
              .ReturnsAsync((PredictionAlgorithm algo, DateTime? before, int? max, bool excludeFirst) =>
              {
                  var logs = new[] { defaultLog };
                  if (before.HasValue)
                      logs = logs.Where(l => l.Timestamp < before.Value).ToArray();
                  return logs;
              });

            logRepo.Setup(r => r.GetBySurveyAndAlgorithmAsync(
               It.IsAny<int>(), It.IsAny<PredictionAlgorithm>(), It.IsAny<DateTime?>(), It.IsAny<int?>()))
                 .ReturnsAsync((int surveyId, PredictionAlgorithm algo, DateTime? before, int? max) =>
                 {
                     var logs = new[] { defaultLog };
                     if (before.HasValue)
                         logs = logs.Where(l => l.Timestamp < before.Value).ToArray();
                     return logs;
                 });

            Survey survey = new Survey(1, "Flamenco 1", "Flamenco 1","Flamenco 1", 4);
            MusicalGenre musicalGenre = new MusicalGenre(4, "Flamenco", "Flamenco", "Flamenco");
            survey.SetMusicalGenre(musicalGenre);

            // ── ISurveyRepository mock ────────────────────────────────────────
            var surveyRepo = new Mock<ISurveyRepository>();
            surveyRepo.Setup(r => r.GetAllAsync())
                      .ReturnsAsync(new[]
                      {
                         survey
                      });
            surveyRepo.Setup(r => r.GetByIdAsync(1))
                      .ReturnsAsync(survey);
            surveyRepo.Setup(r => r.GetByIdAsync(It.Is<int>(id => id != 1)))
                      .ReturnsAsync((Survey?)null);

            // ── IUserSurveyRepository mock ────────────────────────────────────
            var usRepo = new Mock<IUserSurveyRepository>();
            usRepo.Setup(r => r.GetAllRankingsAsync())
                  .ReturnsAsync(Array.Empty<UserSurveyRanking>());

            services.AddSingleton(logRepo.Object);
            services.AddSingleton(surveyRepo.Object);
            services.AddSingleton(usRepo.Object);

            services.AddTransient(_ =>
                new ModelSnapshotService(logRepo.Object, surveyRepo.Object));
            services.AddTransient(_ =>
                new SurveyStatsService(logRepo.Object, surveyRepo.Object));
            services.AddTransient(_ =>
                new BestRoomService(logRepo.Object, surveyRepo.Object, usRepo.Object));
            services.AddTransient(_ =>
                new SvdMatrixService(logRepo.Object, surveyRepo.Object, usRepo.Object));

            var sp = services.BuildServiceProvider();

            var host = new Mock<IHost>();
            host.Setup(h => h.Services).Returns(sp);
            return host.Object;
        }

        private static readonly string LogPath = Path.Combine(
          Path.GetTempPath(),
          $"console_tests_{DateTime.Now:yyyyMMdd_HHmmss}.log");

        // Runs a command and returns the captured Console output.
        public static async Task<string> RunCommandCapture(string[] args, IHost host)
        {
            var swOut = new StringWriter();
            var swErr = new StringWriter();
            var oldOut = Console.Out;
            var oldErr = Console.Error;

            try
            {
                Console.SetOut(swOut);
                Console.SetError(swErr);

                await ConsoleCommandRunner.RunAsync(args, host);

                swOut.Flush();
                swErr.Flush();

                var output = swOut.ToString();
                var error = swErr.ToString();

                return output;
            }
            catch (Exception ex)
            {
                return $"EXCEPTION: {ex.Message}\n{ex.StackTrace}\n{swOut}\n{swErr}";
            }
            finally
            {
                Console.SetOut(oldOut);
                Console.SetError(oldErr);

            }
        }
    }
}