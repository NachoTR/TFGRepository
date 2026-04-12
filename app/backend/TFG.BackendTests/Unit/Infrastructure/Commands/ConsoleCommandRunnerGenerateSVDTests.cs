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
    public class ConsoleCommandRunnerGenerateSVDests
    {
        [Fact]
        public async Task GenerateSvd_OutputContainsMatrixHeader()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "generate-svd" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("SVD RATING MATRIX", output);
        }

        [Fact]
        public async Task GenerateSvd_OutputContainsSurveyCount()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "generate-svd" },
                ConsoleCommandTestsHelper.BuildCommandRunnerHost());

            Assert.Contains("Surveys", output);
        }

        [Fact]
        public async Task GenerateSvd_MaxUsersArgParsed_DoesNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "generate-svd", "--max-users", "20" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }

        [Fact]
        public async Task GenerateSvd_BeforeArgParsed_DoesNotThrow()
        {
            var ex = await Record.ExceptionAsync(() =>
                ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "generate-svd",
                            "--before", "15/06/26 16:30" },
                    ConsoleCommandTestsHelper.BuildCommandRunnerHost()));

            Assert.Null(ex);
        }
    }
}
