using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GetNextComparisonUseCase : IGetNextComparisonUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;

        public GetNextComparisonUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository, IUserRepository userRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
        }

        public async Task<GetNextComparisonResponse> ExecuteAsync(Guid userId, int surveyId)
        {
            var userSurvey = await _userSurveyRepository.GetByIdAsync(userId, surveyId);

            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                            ?? throw new HttpException(404, "Survey not found", "The requested survey does not exist.", "SURVEY_NOT_FOUND");

            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
                throw new HttpException(404, "User not found", "The user with the id " + userId + " was not found", "USER_NOT_FOUND");

            // Extract the ids of the processed audios that are part of the survey (exclude the original audio,
            // which is not part of the comparisons)
            var audioIds = survey.Audios.Select(a => a.Id).ToList();

            // If the user survey doesn't exist (the user is doing it for the first time),
            // create it and add it to the database
            if (userSurvey == null){
                
                userSurvey = new UserSurvey(userId, surveyId);

                // Start the survey with its processed audio ids
                userSurvey.Start(audioIds);

                await _userSurveyRepository.AddAsync(userSurvey);

            }
            // If is either completed or has been cancelled and never completed,
            // we need to start it (or restart it) to get the initial comparison
            else if (userSurvey.Status == SurveyStatus.Completed || 
                     userSurvey.Status == SurveyStatus.NotCompleted)
            {
                // Restart the survey progress
                userSurvey.Start(audioIds);

                // Persist the updated state
                await _userSurveyRepository.UpdateAsync(userSurvey);
            }

            // Get the audio ids for the next comparison
            var (leftId, rightId) = userSurvey.GetNextPair();

            // Get the audio entities for the next comparison
            var left = survey.Audios.First(a => a.Id == leftId);
            var right = survey.Audios.First(a => a.Id == rightId);

            return UserSurveyDTOMapper.FromDomainToGetNextComparisonResponse(
                userSurvey, left, right);
        }
    }
}
