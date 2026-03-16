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
                LeftAudioUrl = StaticFileUrlService.GetAudioUrl(leftAudio.FilePath),
                RightAudioUrl = StaticFileUrlService.GetAudioUrl(rightAudio.FilePath),
                IsFinished = userSurvey.IsSorted,
                CurrentIteration = userSurvey.CurrentIteration
            };
        }
    }
}
