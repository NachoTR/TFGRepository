using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Domain.Entities.Enums;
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

            if (userSurvey == null || userSurvey.Status == SurveyStatus.NotCompleted ||
                userSurvey.Status == SurveyStatus.Completed)
            {
                throw new HttpException(400, "Survey not ready to start", "Survey not ready to start. Please, execute next-comparison first", "SURVEY_NOT_READY_TO_START");
            }

            // Cancel the user's progress in the survey
            userSurvey.Cancel();
            await _userSurveyRepository.UpdateAsync(userSurvey);
        }
    }
}
