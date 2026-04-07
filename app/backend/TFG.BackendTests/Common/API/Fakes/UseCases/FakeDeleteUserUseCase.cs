using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Interfaces.UseCases;

namespace TFG.BackendTests.Common.API.Fakes.UseCases
{
    public class FakeDeleteUserUseCase : IDeleteUserUseCase
    {
        public Guid? ReceivedId;

        public Task ExecuteAsync(Guid id)
        {
            ReceivedId = id;
            return Task.CompletedTask;
        }
    }
}
