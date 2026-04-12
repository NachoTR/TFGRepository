using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class ObtainAllMusicalGenresUseCase : IObtainAllMusicalGenresUseCase
    {

        private readonly IMusicalGenreRepository _musicalGenreRepository;

        public ObtainAllMusicalGenresUseCase(
           IMusicalGenreRepository musicalGenreRepository)
        {
          
            _musicalGenreRepository = musicalGenreRepository;
        }

        public async Task<ObtainAllMusicalGenresResponse> ExecuteAsync()
        {

            var musicalGenres = _musicalGenreRepository.GetAllAsync();

            return MusicalGenreDTOMapper.FromDomainToObtainAllResponse(await musicalGenres);

        }
    }
}
