using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces;
using TFG.Application.Mappers;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class UpdateUserUseCase : IUpdateUserUseCase
    {
        private readonly IUserRepository _userRepository;
        private readonly IMusicalGenreRepository _musicalGenreRepository;

        public UpdateUserUseCase(
            IUserRepository userRepository,
            IMusicalGenreRepository musicalGenreRepository)
        {
            _userRepository = userRepository;
            _musicalGenreRepository = musicalGenreRepository;
        }

        public async Task ExecuteAsync(Guid id, UpdateUserRequest request)
        {
            // Get existing user
            var existingUser = await _userRepository.GetByIdAsync(id)
                                  ?? throw new HttpException(
                                      404,
                                      "User not found",
                                      "The user does not exist.",
                                      "USER_NOT_FOUND"
                                  );

            // Map request to domain
            var updatedUser = UserDTOMapper.FromUpdateRequestToDomain(existingUser, request);
            
            try
            {
                // Update user in database
                await _userRepository.UpdateAsync(updatedUser);
            }
            catch (EntityNotFoundException)
            {
                throw new HttpException(
                    404,
                    "User not found",
                    "The user does not exist.",
                    "USER_NOT_FOUND"
                );
            }
        }
    }
}

