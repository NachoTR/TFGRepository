using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Common.API.Fakes.UseCases
{
    public class FakeCreateUserUseCase : ICreateUserUseCase
    {
        public CreateUserRequest? ReceivedRequest;

        public Task<CreateUserResponse> ExecuteAsync(CreateUserRequest request)
        {
            ReceivedRequest = request;

            return Task.FromResult(new CreateUserResponse
            {
                Id = Guid.NewGuid()
            });
        }
    }
}
