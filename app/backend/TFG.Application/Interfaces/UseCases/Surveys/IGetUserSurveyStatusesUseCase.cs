using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;

namespace TFG.Application.Interfaces.UseCases.Surveys
{
    public interface IGetUserSurveyStatusesUseCase
    {
        Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId);
    }
}
