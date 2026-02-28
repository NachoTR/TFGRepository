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
            var updatedUser = UserDTOMapper.MapUpdateRequestToDomain(existingUser, request);

            // Manage musical genres
            if (request.MusicalGenres != null)
            {
                // If user did not provide any genres but musical genres is not null, it means the user does not have any preferred genres.
                if (!request.MusicalGenres.Any())
                    updatedUser.UserInfo.ClearGenres();
                else
                {
                    var genres = await _musicalGenreRepository.GetByNamesAsync(request.MusicalGenres);

                    var requested = request.MusicalGenres.Select(x => x.Trim()).ToHashSet();
                    var found = genres.Select(g => g.MusicalGenreName).ToHashSet();

                    //Check if the requested genres exist in the database
                    if (requested.Count != found.Count)
                    {
                        throw new HttpException(
                            400,
                            "Invalid musical genres",
                            "One or more musical genres do not exist in the database.",
                            "INVALID_MUSICAL_GENRES"
                        );
                    }

                    updatedUser.UserInfo.ReplaceGenres(genres);
                }
            }

            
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

