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
    public class ConsoleCommandRunnerModelSnapshotTests
    {
        [Fact]
        public async Task Snapshot_NoAlgorithm_RunsAllAlgorithms()
        {
            // When --algorithm is omitted, the runner iterates all enum values.
            // With our minimal log fixture every algorithm produces a ModelSnapshot.
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "snapshot" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            // At least one header should appear in the output
            Assert.Contains("MODEL SNAPSHOT", output);
        }

        [Fact]
        public async Task Snapshot_SpecificAlgorithm_OutputContainsAlgorithmName()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "snapshot", "--algorithm", "svd-k2" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("Svd_k2", output);
        }

        [Fact]
        public async Task Snapshot_OutputContainsUserCount()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "snapshot", "--algorithm", "svd-k2" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("Users:", output);
        }

        [Fact]
        public async Task Snapshot_OutputContainsMae()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "snapshot", "--algorithm", "svd-k2" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("MAE:", output);
        }

        [Fact]
        public async Task Snapshot_MaxUsersArgParsed_DoesNotThrow()
        {
            // If --max-users is parsed incorrectly this will throw
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "svd-k2",
                            "--max-users", "5" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task Snapshot_BeforeArgParsed_DoesNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "svd-k2",
                            "--before", "01/01/26 00:00" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }

}
