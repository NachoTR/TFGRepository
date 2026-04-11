using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Common.API.Fakes.UseCases
{
    public class FakeObtainAllMusicalGenresUseCase : IObtainAllMusicalGenresUseCase
    {
        public Task<ObtainAllMusicalGenresResponse> ExecuteAsync()
        {
            return Task.FromResult(new ObtainAllMusicalGenresResponse
            {
                MusicalGenres = new List<string> { "rock", "pop" }
            });
        }
    }
}
