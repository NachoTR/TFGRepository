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
            var attendance = MapAttendance(request.AnnualConcertAttendance);

            return new User(userId, preferredLanguage, attendance);
        }

        public static User MapUpdateRequestToDomain(User existingUser, UpdateUserRequest request)
        {
            // Map PreferredLanguage
            var preferredLanguage = request.PreferredLanguage != null
              ? MapPreferredLanguage(request.PreferredLanguage)
              : existingUser.UserInfo.PreferredLanguage;

            // Map AnnualConcertAttendance
            var attendance = request.AnnualConcertAttendance != null
              ? MapAttendance(request.AnnualConcertAttendance)
              : existingUser.UserInfo.AnnualConcertAttendance;

            // Map ListeningMethod
            var listeningMethod = request.ListeningMethod != null
              ? MapListeningMethod(request.ListeningMethod)
              : existingUser.UserInfo.ListeningMethod;

            var updatedUser = new User(
               existingUser.Id,
               preferredLanguage,
               attendance,
               listeningMethod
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

            var attendance = user.UserInfo.AnnualConcertAttendance switch
            {
                AnnualConcertAttendance.Zero => "zero",
                AnnualConcertAttendance.OneToTwo => "one_to_two",
                AnnualConcertAttendance.ThreeToFive => "three_to_five",
                AnnualConcertAttendance.MoreThanFive => "more_than_five",
                _ => "zero"
            };

            var listeningMethod = user.UserInfo.ListeningMethod switch
            {
                ListeningMethod.ExternalSpeakers => "external_speakers",
                ListeningMethod.Headphones => "headphones",
                ListeningMethod.Other => "other",
                null => null,
                _ => null
            };

            var musicalGenres = user.UserInfo.MusicalGenres.Select(mg => mg.MusicalGenreName).ToList();

            return new FindUserByIdResponse
            {
                Id = user.Id,
                PreferredLanguage = preferredLanguage,
                AnnualConcertAttendance = attendance,
                ListeningMethod = listeningMethod,
                MusicalGenres = musicalGenres
            };
        }

        private static readonly Dictionary<string, PreferredLanguage> PreferredLanguageMap =
          new(StringComparer.OrdinalIgnoreCase)
          {
            { "es", PreferredLanguage.Es },
            { "en", PreferredLanguage.En }
          };

        private static readonly Dictionary<string, AnnualConcertAttendance> AttendanceMap =
          new(StringComparer.OrdinalIgnoreCase)
          {
            { "zero", AnnualConcertAttendance.Zero },
            { "one_to_two", AnnualConcertAttendance.OneToTwo },
            { "three_to_five", AnnualConcertAttendance.ThreeToFive },
            { "more_than_five", AnnualConcertAttendance.MoreThanFive }
          };

        private static readonly Dictionary<string, ListeningMethod> ListeningMethodMap =
          new(StringComparer.OrdinalIgnoreCase)
          {
            { "external_speakers", ListeningMethod.ExternalSpeakers },
            { "headphones", ListeningMethod.Headphones },
            { "other", ListeningMethod.Other }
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

        private static AnnualConcertAttendance MapAttendance(string value)
        {
            if (AttendanceMap.TryGetValue(value, out var result))
                return result;

            throw new HttpException(
                400,
                "Invalid annualConcertAttendance",
                "The annualConcertAttendance value is invalid.",
                "INVALID_ATTENDANCE"
            );
        }

        private static ListeningMethod MapListeningMethod(string value)
        {
            if (ListeningMethodMap.TryGetValue(value, out var result))
                return result;

            throw new HttpException(
                400,
                "Invalid listeningMethod",
                "The listeningMethod value is invalid.",
                "INVALID_LISTENING_METHOD"
            );
        }
    }
}
