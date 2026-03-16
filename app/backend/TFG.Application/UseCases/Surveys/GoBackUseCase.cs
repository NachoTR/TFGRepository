using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GoBackUseCase : IGoBackUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;

        public GoBackUseCase(IUserSurveyRepository userSurveyRepository)
        {
            _userSurveyRepository = userSurveyRepository;
           
        }

        public async Task ExecuteAsync(int surveyId, GoBackRequest request)
        {
            
            var userSurvey = await _userSurveyRepository.GetByIdAsync(request.UserId, surveyId)
                              ?? throw new HttpException(400, "Survey not started", "Survey not started. Please, execute get next comparison first", "SURVEY_NOT_STARTED");

            // Go back to the previous comparison/iteration (unless its the first one. Then, the user would receive that one)
            userSurvey.GoBack();
            await _userSurveyRepository.UpdateAsync(userSurvey);

        }
    }
}
