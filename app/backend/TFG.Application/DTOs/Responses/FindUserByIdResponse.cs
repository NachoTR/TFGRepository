using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Responses
{
    public class FindUserByIdResponse
    {
        public Guid Id { get; set; }
        public string PreferredLanguage { get; set; }
        public string AnnualConcertAttendance { get; set; }
        public string? ListeningMethod { get; set; }
        public List<string> MusicalGenres { get; set; } = new List<string>();
    }
}
