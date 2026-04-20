using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Services;
using TFG.Domain.Entities.Surveys;

namespace TFG.Application.Mappers
{
    internal class SurveyDTOMapper
    {
        public static GetSurveyAudioUrlsResponse FromDomainToGetSurveyAudioUrlsResponse(Survey survey)
        {
            var audioUrls = survey.Audios
               .Select(a => StaticFileUrlService.GetAudioUrl(a.FilePath))
               .ToList();

            GetSurveyAudioUrlsResponse response = new GetSurveyAudioUrlsResponse
            {
                SurveyId = survey.Id,
                AudioUrls = audioUrls
            };

            return response;
        }
    }
}
