using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Application.Mappers
{
    internal class UserDTOMapper
    {
        public static User FromCreateRequestToDomain(Guid userId, CreateUserRequest request)
        {
            var preferredLanguage = MapPreferredLanguage(request.PreferredLanguage);

            return new User(userId, preferredLanguage);
        }

        public static User FromUpdateRequestToDomain(User existingUser, UpdateUserRequest request)
        {
            // Map PreferredLanguage
            var preferredLanguage = request.PreferredLanguage != null
              ? MapPreferredLanguage(request.PreferredLanguage)
              : existingUser.PreferredLanguage;


            var updatedUser = new User(
               existingUser.Id,
               preferredLanguage
            );

            // Preserve existing musical genres
            if (existingUser.MusicalGenres != null && existingUser.MusicalGenres.Any())
            {
                updatedUser.AddMultipleGenres(existingUser.MusicalGenres);
            }

            return updatedUser;
        }

        public static CreateUserResponse FromDomainToCreateResponse(User user)
        {
            return new CreateUserResponse { Id =  user.Id };
        }

        public static FindUserByIdResponse FromDomainToFindByIdResponse(User user)
        {
            var preferredLanguage = user.PreferredLanguage switch
            {
                PreferredLanguage.Es => "es",
                PreferredLanguage.En => "en",
                PreferredLanguage.Va => "va",
                _ => "es"
            };

            var musicalGenres = user.MusicalGenres.Select(g => new MusicalGenreDTO
            {
                MusicalGenreId = g.Id,
                NameEs = g.NameEs,
                NameEn = g.NameEn,
                NameVa = g.NameVa
            }).ToList();

            return new FindUserByIdResponse
            {
                Id = user.Id,
                PreferredLanguage = preferredLanguage,
                MusicalGenres = musicalGenres
            };
        }

        private static readonly Dictionary<string, PreferredLanguage> PreferredLanguageMap =
          new(StringComparer.OrdinalIgnoreCase)
          {
            { "es", PreferredLanguage.Es },
            { "en", PreferredLanguage.En },
            { "va", PreferredLanguage.Va }
          };

        private static PreferredLanguage MapPreferredLanguage(string? value)
        {
            
            if (PreferredLanguageMap.TryGetValue(value, out var result))
                return result;

            throw new HttpException(
                400,
                "Invalid preferredLanguage",
                "The preferredLanguage value is invalid.",
                "INVALID_PREFERRED_LANGUAGE"
            );
        }
    }
}
