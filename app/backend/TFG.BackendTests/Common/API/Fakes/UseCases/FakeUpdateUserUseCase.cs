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
    public class FakeUpdateUserUseCase : IUpdateUserUseCase
    {
        public Guid? ReceivedId;

        public Task ExecuteAsync(Guid id, UpdateUserRequest request)
        {
            ReceivedId = id;
            return Task.CompletedTask;
        }
    }
}
