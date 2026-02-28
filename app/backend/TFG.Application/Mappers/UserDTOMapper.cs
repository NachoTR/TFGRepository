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
            var preferredLanguage = request.PreferredLanguage switch
            {
                "es" => PreferredLanguage.Es,
                "en" => PreferredLanguage.En,
                null or "" => PreferredLanguage.Es,
                _ => throw new HttpException(
                    400,
                    "Invalid preferredLanguage",
                    "The preferredLanguage value is invalid.",
                    "INVALID_PREFERRED_LANGUAGE"
                )
            };

            var attendance = request.AnnualConcertAttendance switch
            {
                "zero" => AnnualConcertAttendance.Zero,
                "one_to_two" => AnnualConcertAttendance.OneToTwo,
                "three_to_five" => AnnualConcertAttendance.ThreeToFive,
                "more_than_five" => AnnualConcertAttendance.MoreThanFive,
                _ => throw new HttpException(
                    400,
                    "Invalid annualConcertAttendance",
                    "The annualConcertAttendance value is invalid.",
                    "INVALID_ATTENDANCE"
                )
            };

            return new User(userId, preferredLanguage, attendance);
        }

        public static User MapUpdateRequestToDomain(User existingUser, UpdateUserRequest request)
        {
            // Map PreferredLanguage
            var preferredLanguage = existingUser.UserInfo.PreferredLanguage;
            if (request.PreferredLanguage != null) {

                preferredLanguage = request.PreferredLanguage switch
                {
                    "es" => PreferredLanguage.Es,
                    "en" => PreferredLanguage.En,
                    _ => throw new HttpException(
                        400,
                        "Invalid preferredLanguage",
                        "The preferredLanguage value is invalid.",
                        "INVALID_PREFERRED_LANGUAGE"
                    )
                };
            }

            // Map AnnualConcertAttendance
            var attendance = existingUser.UserInfo.AnnualConcertAttendance;
            if (request.AnnualConcertAttendance != null)
            {
                attendance = request.AnnualConcertAttendance switch
                {
                    "zero" => AnnualConcertAttendance.Zero,
                    "one_to_two" => AnnualConcertAttendance.OneToTwo,
                    "three_to_five" => AnnualConcertAttendance.ThreeToFive,
                    "more_than_five" => AnnualConcertAttendance.MoreThanFive,
                    _ => throw new HttpException(
                        400,
                        "Invalid annualConcertAttendance",
                        "The annualConcertAttendance value is invalid.",
                        "INVALID_ATTENDANCE"
                    )
                };
            }

            // Map ListeningMethod
            var listeningMethod = existingUser.UserInfo.ListeningMethod;
            if (request.ListeningMethod != null)
            {
                listeningMethod = request.ListeningMethod switch
                {
                    "external_speakers" => ListeningMethod.ExternalSpeakers,
                    "headphones" => ListeningMethod.Headphones,
                    "other" => ListeningMethod.Other,
                    _ => throw new HttpException(
                        400,
                        "Invalid listeningMethod",
                        "The listeningMethod value is invalid.",
                        "INVALID_LISTENING_METHOD"
                    )
                };
            }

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
    }
}
