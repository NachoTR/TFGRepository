using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Surveys;

namespace TFG.Application.Mappers
{
    internal class SurveyDTOMapper
    {
        public static SurveyIntroResponse FromDomainToIntroResponse(Survey survey)
        {
            return new SurveyIntroResponse
            {
                SurveyId = survey.Id,
                SurveyTitle = survey.Title,
                OriginalAudioUrl = $"/audio_files/{survey.OriginalAudio.FilePath}"
            };
        }
    }
}
