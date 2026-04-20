using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Application.Mappers;
using TFG.Application.Services;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases.Surveys
{
    // Returns the URL of every processed audio belonging to a survey.
    // The frontend calls this once on page mount to pre-download all 4
    // audio files as blobs, eliminating network waits between iterations.
    public class GetSurveyAudioUrlsUseCase : IGetSurveyAudioUrlsUseCase
    {
        private readonly ISurveyRepository _surveyRepository;

        public GetSurveyAudioUrlsUseCase(ISurveyRepository surveyRepository)
        {
            _surveyRepository = surveyRepository;
        }

        public async Task<GetSurveyAudioUrlsResponse> ExecuteAsync(int surveyId)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                ?? throw SurveyHttpExceptionMessages.NotFound();

            return SurveyDTOMapper.FromDomainToGetSurveyAudioUrlsResponse(survey);
        }
    }
}

