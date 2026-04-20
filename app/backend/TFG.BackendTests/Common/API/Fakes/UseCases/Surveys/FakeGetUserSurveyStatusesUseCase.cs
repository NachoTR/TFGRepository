using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Application.DTOs.APIs.Responses;

namespace TFG.BackendTests.Common.API.Fakes.UseCases.Surveys
{
    public class FakeGetUserSurveyStatusesUseCase : IGetUserSurveyStatusesUseCase
    {
        public Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId)
        {
            return Task.FromResult(new GetUserSurveyStatusesResponse
            {
                UserSurveyStatuses = new List<UserSurveyStatusDTO>
            {
                new UserSurveyStatusDTO
                {
                    SurveyId = 1,
                    TitleEs = "Test",
                    Status = "Completed"
                }
            }
            });
        }
    }
}
