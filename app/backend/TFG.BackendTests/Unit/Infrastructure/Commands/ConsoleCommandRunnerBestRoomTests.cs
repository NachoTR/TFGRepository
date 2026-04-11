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
    public class ConsoleCommandRunnerBestRoomTests
    {
        [Fact]
        public async Task BestRoom_OutputContainsBestRoomHeader()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("BEST ROOM", output);
        }

        [Fact]
        public async Task BestRoom_OutputContainsAllGenresLabel()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("ALL genres", output);
        }

        [Fact]
        public async Task BestRoom_GenreArg_LabelContainsGenreName()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room", "--genre", "Flamenco" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("Flamenco", output);
        }

        [Fact]
        public async Task BestRoom_OutputContainsTableHeader()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            // Table column headers
            Assert.Contains("AvgRank", output);
            Assert.Contains("Top1%", output);
        }

        [Fact]
        public async Task BestRoom_OutputContainsLegend()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "best-room" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("least preferred", output);
        }

        [Fact]
        public async Task BestRoom_MaxUsersAndBefore_DoNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "best-room",
                            "--max-users", "20",
                            "--before", "01/06/26 12:00" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }
}
