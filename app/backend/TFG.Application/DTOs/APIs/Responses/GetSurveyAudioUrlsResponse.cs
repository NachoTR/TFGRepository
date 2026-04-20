using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class GetSurveyAudioUrlsResponse
    {
        public int SurveyId { get; set; }
        public List<string> AudioUrls { get; set; } = new();
    }
}
