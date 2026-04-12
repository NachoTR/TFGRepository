using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.UseCases.Surveys;

namespace TFG.BackendTests.Common.API.Fakes.UseCases.Surveys
{
    public class FakeCancelProgressUseCase : ICancelProgressUseCase
    {
        public Task ExecuteAsync(Guid userId, int surveyId)
        {
            return Task.CompletedTask;
        }
    }
}
