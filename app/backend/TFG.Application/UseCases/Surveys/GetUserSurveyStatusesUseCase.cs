using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GetUserSurveyStatusesUseCase : IGetUserSurveyStatusesUseCase
    {

        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;

        public GetUserSurveyStatusesUseCase(
            IUserSurveyRepository userSurveyRepository, 
            ISurveyRepository surveyRepository, 
            IUserRepository userRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
        }

        public async Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId)
        {
            var UserSurveys = await _userSurveyRepository.GetAllByUserIdAsync(userId);

            var Surveys = await _surveyRepository.GetAllAsync();

            var user = await _userRepository.GetByIdAsync(userId);

            if (user == null)
                throw new HttpException(404, "User not found", "The user with the id " + userId + " was not found", "USER_NOT_FOUND");

            var preferredGenreIds = user.MusicalGenres
                .Select(g => g.Id)
                .ToHashSet();

            var UserSurveysDict = UserSurveys.ToDictionary(us => us.SurveyId);

            var surveyDtos = Surveys
            // Firstly we order the surveys by whether their genre is in the user's preferred genres, so that surveys of preferred genres appear first
            .OrderByDescending(s => preferredGenreIds.Contains(s.MusicalGenreId))
            // Then we order them by genre name, so that surveys of the same genre are grouped together and ordered alphabetically by genre
            .ThenBy(s => s.MusicalGenre.MusicalGenreName)
            // Finally, we order them by title, so that surveys of the same genre are ordered alphabetically by title
            .ThenBy(s => s.Title)
            .Select(s =>
            {
                UserSurveysDict.TryGetValue(s.Id, out var userSurvey);

                return new UserSurveyStatusDTO
                {
                    SurveyId = s.Id,
                    Title = s.Title,
                    Status = MapStatus(userSurvey?.Status ?? SurveyStatus.NotCompleted)
                };
            }).ToList();

            return new GetUserSurveyStatusesResponse
            {
                UserSurveyStatuses = surveyDtos
            };


        }

        private static string MapStatus(SurveyStatus status)
        {
            return status switch
            {
                SurveyStatus.NotCompleted => "not-completed",
                SurveyStatus.InProgress => "in-progress",
                SurveyStatus.Completed => "completed",
                _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
            };
        }
    }
}
