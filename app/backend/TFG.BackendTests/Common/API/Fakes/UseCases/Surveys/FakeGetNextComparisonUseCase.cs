using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases.Surveys;

namespace TFG.BackendTests.Common.API.Fakes.UseCases.Surveys
{
    public class FakeGetNextComparisonUseCase : IGetNextComparisonUseCase
    {
        public Task<GetNextComparisonResponse> ExecuteAsync(Guid userId,int surveyId)
        {
            return Task.FromResult(new GetNextComparisonResponse
            {
                SurveyId = surveyId,
                LeftAudioUrl = "left.mp3",
                RightAudioUrl = "right.mp3",
                CurrentIteration = 1
            });
        }
    }
}
