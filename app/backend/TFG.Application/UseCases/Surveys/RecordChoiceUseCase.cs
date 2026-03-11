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
        private readonly IUserRepository _userRepository;
        private readonly ISurveyRepository _surveyRepository;

        public RecordChoiceUseCase(
            IUserSurveyRepository userSurveyRepository,
            IUserRepository userRepository,
            ISurveyRepository surveyRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _userRepository = userRepository;
            _surveyRepository = surveyRepository;
        }

        public async Task<NextComparisonResponse> ExecuteAsync(int surveyId, RecordChoiceRequest request)
        {
            
            var userSurvey = await _userSurveyRepository.GetByIdAsync(request.UserId, surveyId)
                             ?? throw new HttpException(400, "Survey not started","Survey not started. Please, execute get next comparison first", "SURVEY_NOT_STARTED");

            // Record the user's choice for the current comparison
            userSurvey.RecordChoice(request.LeftAudioId, request.RightAudioId, request.PreferRight);

            await _userSurveyRepository.UpdateAsync(userSurvey);

            // If the audio preference list is sorted, complete the survey and save the user info snapshot
            if (userSurvey.IsSorted)
            {
                var user = await _userRepository.GetByIdAsync(request.UserId)
                           ?? throw new HttpException(404, "User not found", "The user with the id " + request.UserId + " was not found", "USER_NOT_FOUND");

                // Save current user info 
                var snapshot = new UserSurveySnapshot(
                    request.UserId, surveyId,
                    user.UserInfo.AnnualConcertAttendance,
                    user.UserInfo.ListeningMethod,
                    user.UserInfo.MusicalGenres);

                userSurvey.Complete(snapshot);
                await _userSurveyRepository.UpdateAsync(userSurvey);

                // Notify the client that the survey is complete 
                return UserSurveyDTOMapper.FromDomainToNextComparisonResponse(
                userSurvey, null, null);
            }

            var (leftId, rightId) = userSurvey.GetNextPair();
            var survey = await _surveyRepository.GetByIdAsync(surveyId);
            var left = survey!.Audios.First(a => a.Id == leftId);
            var right = survey.Audios.First(a => a.Id == rightId);

            // Give to the client the next comparison to solve
            return UserSurveyDTOMapper.FromDomainToNextComparisonResponse(
                userSurvey, left, right);
        }
    }
}
