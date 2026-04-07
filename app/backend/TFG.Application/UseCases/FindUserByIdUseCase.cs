using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class FindUserByIdUseCase : IFindUserByIdUseCase
    {
        private readonly IUserRepository _userRepository;

        public FindUserByIdUseCase(
            IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task<FindUserByIdResponse> ExecuteAsync(Guid id)
        {
            var user = await _userRepository.GetByIdAsync(id)
                ?? throw UserHttpExceptionMessages.NotFound();

            return UserDTOMapper.FromDomainToFindByIdResponse(user);
        }
    }
}
