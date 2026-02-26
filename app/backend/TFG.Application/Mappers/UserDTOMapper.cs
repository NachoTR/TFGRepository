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
                _ => throw new AppException(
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
                _ => throw new AppException(
                    400,
                    "Invalid annualConcertAttendance",
                    "The annualConcertAttendance value is invalid.",
                    "INVALID_ATTENDANCE"
                )
            };

            return new User(userId, preferredLanguage, attendance);
        }

        public static CreateUserResponse FromDomainToCreateUserResponse(User user)
        {
           

            return new CreateUserResponse { Id =  user.Id };
        }
    }
}
