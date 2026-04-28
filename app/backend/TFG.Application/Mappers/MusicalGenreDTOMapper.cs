using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Domain.Entities;


namespace TFG.Application.Mappers
{
    internal class MusicalGenreDTOMapper
    {
        public static ObtainAllMusicalGenresResponse FromDomainToObtainAllResponse(IEnumerable<MusicalGenre> genres)
        {
            ObtainAllMusicalGenresResponse response = new ObtainAllMusicalGenresResponse();

            foreach (var genre in genres)
            {
                response.MusicalGenres.Add(new MusicalGenreDTO
                {
                    MusicalGenreId = genre.Id,
                    NameEs = genre.NameEs,
                    NameEn = genre.NameEn,
                    NameVa = genre.NameVa,
                });
            }

            return response;
        }
    }
}
