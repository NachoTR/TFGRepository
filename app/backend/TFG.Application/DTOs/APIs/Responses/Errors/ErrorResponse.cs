using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses.Errors
{
    public class ErrorResponse
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string ErrorCode { get; set; }
        public string TraceId { get; set; }
    }
}
