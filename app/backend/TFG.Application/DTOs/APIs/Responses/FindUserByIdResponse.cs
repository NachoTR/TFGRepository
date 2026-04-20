using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class FindUserByIdResponse
    {
        [JsonPropertyName("userId")]
        public Guid Id { get; set; }
        public string PreferredLanguage { get; set; }
        public List<MusicalGenreDTO> MusicalGenres { get; set; } = new List<MusicalGenreDTO>();
    }
}
