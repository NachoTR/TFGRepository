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
using TFG.Domain.Entities.Enums;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GoBackUseCase : IGoBackUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;

        public GoBackUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository, IUserRepository userRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
        }

        public async Task ExecuteAsync(Guid userId, int surveyId)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                           ?? throw new HttpException(404, "Survey not found", "The requested survey does not exist.", "SURVEY_NOT_FOUND");

            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
                throw new HttpException(404, "User not found", "The user with the id " + userId + " was not found", "USER_NOT_FOUND");

            var userSurvey = await _userSurveyRepository.GetByIdAsync(userId, surveyId);

            if (userSurvey == null || userSurvey.Status == SurveyStatus.NotCompleted ||
               userSurvey.Status == SurveyStatus.Completed)
            {
                throw new HttpException(400, "Survey not ready to start", "Survey not ready to start. Please, execute next-comparison first", "SURVEY_NOT_READY_TO_START");
            }
            
            // Go back to the previous comparison/iteration (unless its the first one. Then, the user would receive that one)
            userSurvey.GoBack();
            await _userSurveyRepository.UpdateAsync(userSurvey);

        }
    }
}
