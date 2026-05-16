using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class CreateUserUseCase : ICreateUserUseCase
    {
        private readonly IUserRepository _userRepository;

        public CreateUserUseCase(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<CreateUserResponse> ExecuteAsync(CreateUserRequest request) 
        {
            var userId = Guid.NewGuid();

            var user = UserDTOMapper.FromCreateRequestToDomain(userId, request);
          
           await _userRepository.AddAsync(user);

           return UserDTOMapper.FromDomainToCreateResponse(user);
        }
    }
}
