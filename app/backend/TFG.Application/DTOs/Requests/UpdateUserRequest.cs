using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.Requests
{
    public class UpdateUserRequest
    {
        public string? PreferredLanguage { get; set; }
        public string? AnnualConcertAttendance { get; set; }
        public List<string>? MusicalGenres { get; set; }
        public string? ListeningMethod { get; set; }
    }
}
