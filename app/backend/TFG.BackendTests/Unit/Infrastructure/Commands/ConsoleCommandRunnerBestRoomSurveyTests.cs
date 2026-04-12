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
    public class ConsoleCommandRunnerBestRoomSurveyTests
    {
        [Fact]
        public async Task BestRoomSurvey_ValidId_OutputContainsHeader()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room-survey", "--survey-id", "1" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("BEST ROOM", output);
        }

        [Fact]
        public async Task BestRoomSurvey_UnknownSurvey_WritesErrorToStderr()
        {
            var sw = new StringWriter();
            Console.SetError(sw);
            try
            {
                await ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "best-room-survey", "--survey-id", "999" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost());
            }
            finally { Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true }); }

            Assert.Contains("not found", sw.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task BestRoomSurvey_MaxUsersAndBefore_DoNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "best-room-survey",
                            "--survey-id", "1",
                            "--max-users", "5",
                            "--before", "31/12/26 23:59" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }
}
