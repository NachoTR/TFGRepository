using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Responses
{
    public class SurveyIntroResponse
    {
        public int SurveyId { get; set; }
        public string SurveyTitle { get; set; } = null!;
        public string OriginalAudioUrl { get; set; } = null!;
    }
}
