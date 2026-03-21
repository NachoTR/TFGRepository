using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class CancelProgressUseCase : ICancelProgressUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;

        public CancelProgressUseCase(IUserSurveyRepository userSurveyRepository)
        {
            _userSurveyRepository = userSurveyRepository;
        }

        public async Task ExecuteAsync(int surveyId, CancelProgressRequest request)
        {

            var userSurvey = await _userSurveyRepository.GetByIdAsync(request.UserId, surveyId);

            if (userSurvey == null)
            {
                throw new HttpException(400, "Survey not started", "Survey not started. Please, execute get next comparison first", "SURVEY_NOT_STARTED");
            }

            // Cancel the user's progress in the survey
            userSurvey.Cancel();
            await _userSurveyRepository.UpdateAsync(userSurvey);
        }
    }
}
