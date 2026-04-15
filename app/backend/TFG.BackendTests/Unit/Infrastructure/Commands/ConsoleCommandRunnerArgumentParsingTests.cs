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
    public class ConsoleCommandRunnerArgumentParsingTests
    {
        // ── Algorithm resolution ──────────────────────────────────────────────

        [Theory]
        [InlineData("svd-k1")]
        [InlineData("svd-k2")]
        [InlineData("svd-k3")]
        [InlineData("svd-k4")]
        [InlineData("svd-k5")]
        [InlineData("svd-kfull")]
        [InlineData("funksvd")]
        [InlineData("ranknet")]
        public async Task AlgorithmArg_AllValidValues_DoNotThrow(string algoArg)
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", algoArg },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task AlgorithmArg_InvalidValue_Throws()
        {
            await Assert.ThrowsAnyAsync<Exception>(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "bogus-algo" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));
        }

        // ── Date parsing ──────────────────────────────────────────────────────

        [Theory]
        [InlineData("01/01/26 00:00")]
        [InlineData("15/06/26 16:30")]
        [InlineData("31/12/26 23:59")]
        public async Task BeforeArg_ValidDates_DoNotThrow(string dateStr)
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "svd-k2",
                            "--before", dateStr },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task BeforeArg_WrongFormat_Throws()
        {
            await Assert.ThrowsAnyAsync<Exception>(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "svd-k2",
                            "--before", "2026-01-01" },   // wrong format
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));
        }

        // ── Missing argument value ────────────────────────────────────────────

        [Fact]
        public async Task MaxUsersArg_ValidInteger_DoesNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "snapshot", "--algorithm", "svd-k2",
                            "--max-users", "42" },
                     ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task SurveyIdArg_ValidInteger_DoesNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "survey-stats", "--algorithm", "svd-k2",
                            "--survey-id", "1" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }
}
