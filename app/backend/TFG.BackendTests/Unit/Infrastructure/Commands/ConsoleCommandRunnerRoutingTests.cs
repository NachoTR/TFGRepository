using Microsoft.Extensions.Hosting;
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
    public class ConsoleCommandRunnerRoutingTests
    {
        private readonly IHost _host = ConsoleCommandTestsHelper.BuildCommandRunnerHost();

        [Fact]
        public async Task UnknownCommand_WritesToConsole()
        {
            var output = await ConsoleCommandTestsHelper.RunCommandCapture(
                new[] { "--command", "does-not-exist" }, _host);

            Assert.Contains("Unknown", output, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task SurveyStats_MissingSurveyId_WritesErrorMessage()
        {
            var sw = new StringWriter();
            Console.SetError(sw);
            try
            {
                await ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "survey-stats" }, _host);
            }
            finally { Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true }); }

            Assert.Contains("survey-id", sw.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task BestRoomSurvey_MissingSurveyId_WritesErrorMessage()
        {
            var sw = new StringWriter();
            Console.SetError(sw);
            try
            {
                await ConsoleCommandRunner.RunAsync(
                    new[] { "--command", "best-room-survey" }, _host);
            }
            finally { Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true }); }

            Assert.Contains("survey-id", sw.ToString(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
