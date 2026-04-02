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
                            ?? throw new HttpException(404, "Survey not found", "The requested survey does not exist.", "SURVEY_NOT_FOUND");

            Guid.TryParse(request.UserId, out var guid);

            var user = await _userRepository.GetByIdAsync(guid);

            if (user == null)
                throw new HttpException(404, "User not found", "The user with the id " + request.UserId + " was not found", "USER_NOT_FOUND");

            var userSurvey = await _userSurveyRepository.GetByIdAsync(guid, surveyId);

            if (userSurvey == null || userSurvey.Status == Domain.Entities.Enums.SurveyStatus.NotCompleted ||
                userSurvey.Status == Domain.Entities.Enums.SurveyStatus.Completed)
            {
                throw new HttpException(400, "Survey not ready to start", "Survey not ready to start. Please, execute next-comparison first", "SURVEY_NOT_READY_TO_START");
            }

            // Record the user's choice for the current comparison
            bool Finished = userSurvey.RecordChoice(request.PreferRight);

            await _userSurveyRepository.UpdateAsync(userSurvey);

            return Finished;
        }
    }
}
