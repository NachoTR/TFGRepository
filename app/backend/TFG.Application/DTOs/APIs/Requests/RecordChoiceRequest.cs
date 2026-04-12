using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Requests
{
    public class RecordChoiceRequest
    {
        public string UserId { get; set; }
        public bool PreferRight { get; set; }
    }
}
