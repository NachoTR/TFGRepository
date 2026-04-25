using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases.Surveys;

namespace TFG.BackendTests.Common.API.Fakes.UseCases
{
    public class FakeGetSurveyAudioUrlsUseCase : IGetSurveyAudioUrlsUseCase
    {
        public Task<GetSurveyAudioUrlsResponse> ExecuteAsync(int surveyId)
        {
            return Task.FromResult(new GetSurveyAudioUrlsResponse
            {
                SurveyId = surveyId,
                AudioUrls = new List<string>
                {
                    "https://example.com/audio1.mp3",
                    "https://example.com/audio2.mp3"
                }
            });
        }
    }
}
