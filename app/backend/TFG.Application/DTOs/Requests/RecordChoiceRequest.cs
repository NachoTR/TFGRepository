using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Requests
{
    public class RecordChoiceRequest
    {
        public Guid UserId { get; set; }
        public int LeftAudioId { get; set; }
        public int RightAudioId { get; set; }
        public bool PreferRight { get; set; }
    }
}
