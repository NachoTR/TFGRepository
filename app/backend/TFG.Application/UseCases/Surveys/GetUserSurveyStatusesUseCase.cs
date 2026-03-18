using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs;
using TFG.Application.DTOs.Responses;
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

        public GetUserSurveyStatusesUseCase(IUserSurveyRepository userSurveyRepository, ISurveyRepository surveyRepository)
        {
            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
        }

        public async Task<GetUserSurveyStatusesResponse> ExecuteAsync(Guid userId)
        {
            var UserSurveys = await _userSurveyRepository.GetAllByUserIdAsync(userId);

            var Surveys = await _surveyRepository.GetAllAsync();

            var UserSurveysDict = UserSurveys.ToDictionary(us => us.SurveyId);

            var surveyDtos = Surveys.Select(s =>
            {
                UserSurveysDict.TryGetValue(s.Id, out var userSurvey);

                return new UserSurveyStatusDTO
                {
                    SurveyId = s.Id,
                    Title = s.Title,
                    Status = userSurvey?.Status ?? SurveyStatus.NotStarted
                };
            }).ToList();

            return new GetUserSurveyStatusesResponse
            {
                UserSurveyStatuses = surveyDtos
            };


        }
    }
}
