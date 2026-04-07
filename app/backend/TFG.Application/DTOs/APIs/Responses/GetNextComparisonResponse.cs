using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class GetNextComparisonResponse
    {
        public int SurveyId { get; set; }
        public string LeftAudioUrl { get; set; } = null!;
        public string RightAudioUrl { get; set; } = null!;
        public int CurrentIteration { get; set; }  // 1-based
    }
}
