using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.Mappers;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class UpdateUserUseCase : IUpdateUserUseCase
    {
        private readonly IUserRepository _userRepository;

        public UpdateUserUseCase(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task ExecuteAsync(Guid id, UpdateUserRequest request)
        {
            // Get existing user
            var existingUser = await _userRepository.GetByIdAsync(id)
                                  ?? throw UserHttpExceptionMessages.NotFound();

            // Map request to domain
            var updatedUser = UserDTOMapper.FromUpdateRequestToDomain(existingUser, request);
            
            
            // Update user in database
            await _userRepository.UpdateAsync(updatedUser);
           
        }
    }
}

