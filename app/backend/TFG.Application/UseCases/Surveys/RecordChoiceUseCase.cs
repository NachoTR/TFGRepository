using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class RecordChoiceUseCase : IRecordChoiceUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;

        public RecordChoiceUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository, IUserRepository userRepository){
            
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;  

        }

        public async Task<bool> ExecuteAsync(int surveyId, RecordChoiceRequest request)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                            ?? throw SurveyHttpExceptionMessages.NotFound();

            Guid.TryParse(request.UserId, out var guid);

            var user = await _userRepository.GetByIdAsync(guid)
                            ?? throw UserHttpExceptionMessages.NotFound();

            var userSurvey = await _userSurveyRepository.GetByIdAsync(guid, surveyId);

            if (userSurvey == null || userSurvey.Status == Domain.Entities.Enums.SurveyStatus.NotCompleted ||
                userSurvey.Status == Domain.Entities.Enums.SurveyStatus.Completed)
            {
                throw SurveyHttpExceptionMessages.NotStarted();
            }

            // Record the user's choice for the current comparison
            bool Finished = userSurvey.RecordChoice(request.PreferRight);

            await _userSurveyRepository.UpdateAsync(userSurvey);

            return Finished;
        }
    }
}
