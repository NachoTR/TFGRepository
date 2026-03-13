using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;
using TFG.Application.DTOs;
using TFG.Application.Services;
using TFG.Domain.Entities.Surveys;

namespace TFG.Application.Mappers
{
    internal class UserSurveyDTOMapper
    {
        public static GetNextComparisonResponse FromDomainToGetNextComparisonResponse(
              UserSurvey userSurvey,
              Audio? leftAudio,
              Audio? rightAudio
            )
        {
            return new GetNextComparisonResponse
            {
                SurveyId = userSurvey.SurveyId,
                LeftAudio = leftAudio == null ? null : new ProcessedAudioDto
                {
                    AudioId = leftAudio.Id,
                    Url = StaticFileUrlService.GetAudioUrl(leftAudio.FilePath)
                },
                RightAudio = rightAudio == null ? null : new ProcessedAudioDto
                {
                    AudioId = rightAudio.Id,
                    Url = StaticFileUrlService.GetAudioUrl(rightAudio.FilePath)
                },
                IsFinished = userSurvey.IsSorted,
                CurrentIteration = userSurvey.CurrentIteration
            };
        }
    }
}
