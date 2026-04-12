using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Domain.Entities;


namespace TFG.Application.Mappers
{
    internal class MusicalGenreDTOMapper
    {
        public static ObtainAllMusicalGenresResponse FromDomainToObtainAllResponse(IEnumerable<MusicalGenre> genres)
        {
            return new ObtainAllMusicalGenresResponse
            {
                MusicalGenres = genres
                    .Select(g => g.MusicalGenreName)
                    .OrderBy(x => x)
                    .ToList()
            };
        }
    }
}
