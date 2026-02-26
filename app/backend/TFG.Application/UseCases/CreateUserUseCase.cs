using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces;
using TFG.Application.Mappers;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class CreateUserUseCase : ICreateUserUseCase
    {
        private readonly IUserRepository _userRepository;
        private readonly IMusicalGenreRepository _musicalGenreRepository;

        public CreateUserUseCase(
            IUserRepository userRepository,
            IMusicalGenreRepository musicalGenreRepository)
        {
            _userRepository = userRepository;
            _musicalGenreRepository = musicalGenreRepository;
        }

        public async Task<CreateUserResponse> ExecuteAsync(CreateUserRequest request) 
        {
            var userId = Guid.NewGuid();

            var user = UserDTOMapper.FromCreateRequestToDomain(userId, request);

            // Resolve genres from DB
            var genres = await _musicalGenreRepository.GetByNamesAsync(request.MusicalGenres);

            // Validation: ensure all requested genres exist
            var requested = request.MusicalGenres.Select(x => x.Trim()).ToHashSet();
            var found = genres.Select(g => g.MusicalGenreName).ToHashSet();

            if (found.Count != requested.Count)
            {
                throw new AppException(
                    400,
                    "Invalid musical genres",
                    "One or more musical genres do not exist in the database.",
                    "INVALID_MUSICAL_GENRES"
                );
            }

            foreach (var genre in genres)
            {
                user.UserInfo.AddGenre(genre);
            }

            await _userRepository.AddAsync(user);

           return UserDTOMapper.FromDomainToCreateUserResponse(user);
        }
    }
}
