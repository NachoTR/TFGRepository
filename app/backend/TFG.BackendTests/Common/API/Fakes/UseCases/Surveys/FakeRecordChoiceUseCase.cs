using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Interfaces.UseCases.Surveys;

namespace TFG.BackendTests.Common.API.Fakes.UseCases.Surveys
{
    public class FakeRecordChoiceUseCase : IRecordChoiceUseCase
    {
        public Task<bool> ExecuteAsync(int surveyId, RecordChoiceRequest request)
        {
            return Task.FromResult(true);
        }
    }
}
