using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class GetUserSurveyStatusesResponse
    {
        public List<UserSurveyStatusDTO> UserSurveyStatuses { get; set; }
    }
}
