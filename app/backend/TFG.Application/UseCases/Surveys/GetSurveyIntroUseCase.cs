using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    public class GetSurveyIntroUseCase : IGetSurveyIntroUseCase
    {
        private readonly ISurveyRepository _surveyRepository;

        public GetSurveyIntroUseCase(ISurveyRepository surveyRepository)
        {
            _surveyRepository = surveyRepository;
        }

        public async Task<SurveyIntroResponse> ExecuteAsync(int surveyId)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId);

            if (survey == null)
            {
                throw new HttpException(
                    404,
                    "Survey not found",
                    "The requested survey does not exist.",
                    "SURVEY_NOT_FOUND"
                );
            }

            return SurveyDTOMapper.FromDomainToIntroResponse(survey);
        }
    }
}
