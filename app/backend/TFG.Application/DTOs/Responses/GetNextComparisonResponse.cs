using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Responses
{
    public class GetNextComparisonResponse
    {
        public int SurveyId { get; set; }
        public ProcessedAudioDto? LeftAudio { get; set; } = null!;
        public ProcessedAudioDto? RightAudio { get; set; } = null!;
        public bool IsFinished { get; set; }
        public int CurrentIteration { get; set; }  // 1-based
    }
}
