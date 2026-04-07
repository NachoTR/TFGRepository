using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class CancelProgressUseCase : ICancelProgressUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;

        public CancelProgressUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository, IUserRepository userRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
        }

        public async Task ExecuteAsync(Guid userId, int surveyId)
        {

            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                           ?? throw SurveyHttpExceptionMessages.NotFound();

            var user = await _userRepository.GetByIdAsync(userId)
                           ?? throw UserHttpExceptionMessages.NotFound();

            var userSurvey = await _userSurveyRepository.GetByIdAsync(userId, surveyId);

            if (userSurvey == null || userSurvey.Status == SurveyStatus.NotCompleted ||
                userSurvey.Status == SurveyStatus.Completed)
            {
                throw SurveyHttpExceptionMessages.NotStarted();
            }

            // Cancel the user's progress in the survey
            userSurvey.Cancel();
            await _userSurveyRepository.UpdateAsync(userSurvey);
        }
    }
}
