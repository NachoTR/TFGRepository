using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Common.API.Fakes.UseCases
{
    public class FakeFindUserByIdUseCase : IFindUserByIdUseCase
    {
        public Guid? ReceivedId;

        public Task<FindUserByIdResponse> ExecuteAsync(Guid id)
        {
            ReceivedId = id;

            return Task.FromResult(new FindUserByIdResponse
            {
                Id = id,
                PreferredLanguage = "en",
                MusicalGenres = new List<MusicalGenreDTO> { new MusicalGenreDTO {MusicalGenreId = 1,NameEn = "rock" , NameEs = "rock"} }
            });
        }
    }
}
