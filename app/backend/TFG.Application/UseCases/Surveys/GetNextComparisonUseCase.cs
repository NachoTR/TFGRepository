using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GetNextComparisonUseCase : IGetNextComparisonUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;

        public GetNextComparisonUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
        }

        public async Task<GetNextComparisonResponse> ExecuteAsync(Guid userId, int surveyId)
        {
            var userSurvey = await _userSurveyRepository.GetByIdAsync(userId, surveyId);

            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                            ?? throw new HttpException(404, "Survey not found", "The requested survey does not exist.", "SURVEY_NOT_FOUND");

            // Extract the ids of the processed audios that are part of the survey (exclude the original audio,
            // which is not part of the comparisons)
            var processedIds = survey.Audios.Where(a => !a.IsOriginal).Select(a => a.Id).ToList();

            // If the user survey doesn't exist (the user is doing it for the first time),
            // create it and add it to the database
            if (userSurvey == null){
                
                userSurvey = new UserSurvey(userId, surveyId);

                // Start the survey with its processed audio ids
                userSurvey.Start(processedIds);

                await _userSurveyRepository.AddAsync(userSurvey);

            }
            // The survey exists but there is no active progress
            // This can happen if the user cancelled the survey or finished it
            // and is now starting it again.
            else if (userSurvey.Progress == null)
            {
                // Restart the survey progress
                userSurvey.Start(processedIds);

                // Persist the updated state
                await _userSurveyRepository.UpdateAsync(userSurvey);
            }

            // True if the survey audios are sorted (notify the client that the survey is completed)
            if (userSurvey.IsSorted)
                return UserSurveyDTOMapper.FromDomainToGetNextComparisonResponse(
                userSurvey, null, null);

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
