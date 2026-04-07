using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;

namespace TFG.Application.Interfaces.UseCases
{
    public interface ICreateUserUseCase
    {
        Task<CreateUserResponse> ExecuteAsync(CreateUserRequest request);
    }
}
