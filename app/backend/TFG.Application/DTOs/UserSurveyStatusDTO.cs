using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Application.DTOs
{
    internal class UserSurveyStatusDTO
    {
        public int SurveyId { get; set; }   
        public string Title { get; set; }
        public SurveyStatus Status { get; set; }
    }
}
