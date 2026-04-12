using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Common.API.Fakes.UseCases.Exceptions
{
    public class ThrowingFindUserUseCase : IFindUserByIdUseCase
    {
        public Task<FindUserByIdResponse> ExecuteAsync(Guid id)
        {
            throw new Exception("boom");
        }
    }
}
