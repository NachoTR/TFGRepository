using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces;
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
            var user = await _userRepository.GetByIdAsync(id);

            if (user == null)
                throw new AppException(404, "User not found","The user with the id " + id + " was not found","USER_NOT_FOUND");

            return UserDTOMapper.FromDomainToFindUserByIdResponse(user);
        }
    }
}
