using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class ObtainAllMusicalGenresResponse
    {
        public List<MusicalGenreDTO> MusicalGenres { get; set; } = new List<MusicalGenreDTO>();
    }
}
