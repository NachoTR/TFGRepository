using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Application.DTOs
{
    public class UserSurveyStatusDTO
    {
        public int SurveyId { get; set; }   
        public string TitleEs { get; set; }
        public string TitleEn { get; set; }
        public string TitleVa { get; set; }
        public string Status { get; set; }
    }
}
