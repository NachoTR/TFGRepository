using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Requests;
using TFG.Application.DTOs.Responses;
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

        public static User MapUpdateRequestToDomain(User existingUser, UpdateUserRequest request)
        {
            // Map PreferredLanguage
            var preferredLanguage = request.PreferredLanguage != null
              ? MapPreferredLanguage(request.PreferredLanguage)
              : existingUser.UserInfo.PreferredLanguage;


            var updatedUser = new User(
               existingUser.Id,
               preferredLanguage
            );

            updatedUser.UserInfo.AddMultipleGenres(existingUser.UserInfo.MusicalGenres); // Preserve existing genres

            return updatedUser;
        }

        public static CreateUserResponse FromDomainToCreateResponse(User user)
        {
           

            return new CreateUserResponse { Id =  user.Id };
        }

        public static FindUserByIdResponse FromDomainToFindByIdResponse(User user)
        {
            var preferredLanguage = user.UserInfo.PreferredLanguage switch
            {
                PreferredLanguage.Es => "es",
                PreferredLanguage.En => "en",
                _ => "es"
            };

            var musicalGenres = user.UserInfo.MusicalGenres.Select(mg => mg.MusicalGenreName).ToList();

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
            { "en", PreferredLanguage.En }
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
