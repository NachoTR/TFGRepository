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

        public async Task<NextComparisonResponse> ExecuteAsync(Guid userId, int surveyId)
        {
            var userSurvey = await _userSurveyRepository.GetByIdAsync(userId, surveyId);

            
            if (userSurvey == null || userSurvey.Progress == null)
            {
                // If the user survey doesn't exist (the user is doing it for the first time or redoing it), create it
                if (userSurvey == null)
                {
                    userSurvey = new UserSurvey(userId, surveyId);
                }

                var survey = await _surveyRepository.GetByIdAsync(surveyId)
                             ?? throw new HttpException(404, "Survey not found", "The requested survey does not exist.", "SURVEY_NOT_FOUND");

                var processedIds = survey.Audios.Where(a => !a.IsOriginal).Select(a => a.Id).ToList();

                // Start the survey with its processed audio ids
                userSurvey.Start(processedIds);
                await _userSurveyRepository.UpdateAsync(userSurvey);
            }

            // True if the the survey audios are sorted (notify the client that the survey is completed)
            if (userSurvey.IsSorted)
                return UserSurveyDTOMapper.FromDomainToNextComparisonResponse(
                userSurvey, null, null);

            // Get the audio ids for the next comparison
            var (leftId, rightId) = userSurvey.GetNextPair();

            // Get the audio entities for the next comparison
            var surveyForMapping = await _surveyRepository.GetByIdAsync(surveyId);
            var left = surveyForMapping!.Audios.First(a => a.Id == leftId);
            var right = surveyForMapping.Audios.First(a => a.Id == rightId);

            return UserSurveyDTOMapper.FromDomainToNextComparisonResponse(
                userSurvey, left, right);
        }
    }
}
