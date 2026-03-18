using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Responses
{
    class GetUserSurveyStatusesResponse
    {
        public List<SurveyResponse> Surveys { get; set; } = new List<SurveyResponse>();
    }
}
