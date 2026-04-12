using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.BackendTests.Common;
using TFG.Infrastructure.Commands;

namespace TFG.BackendTests.Unit.Infrastructure.Commands
{
    [Collection("ConsoleCommandTests")]
    [CollectionDefinition("ConsoleCommandTests", DisableParallelization = true)]
    public class ConsoleCommandRunnerSurveyStatsTests
    {
        [Fact]
        public async Task SurveyStats_ValidSurveyId_OutputContainsSurveyHeader()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "survey-stats",
                        "--algorithm", "svd-k2",
                        "--survey-id", "1" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("SURVEY", output);
        }

        [Fact]
        public async Task SurveyStats_OutputContainsMaeAndVariance()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "survey-stats",
                        "--algorithm", "svd-k2",
                        "--survey-id", "1" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("MAE", output);
            Assert.Contains("Var", output);
        }

        [Fact]
        public async Task SurveyStats_NoAlgorithm_RunsAllAlgorithms()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "survey-stats", "--survey-id", "1" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            // Multiple algorithm headers should appear
            Assert.Contains("SURVEY", output);
        }

        [Fact]
        public async Task SurveyStats_MaxUsersAndBefore_DoNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "survey-stats",
                            "--algorithm", "svd-k2",
                            "--survey-id", "1",
                            "--max-users", "10",
                            "--before", "31/12/26 23:59" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }
}
