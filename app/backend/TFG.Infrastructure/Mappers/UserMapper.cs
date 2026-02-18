using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Persistence = TFG.Infrastructure.Persistence.Migrations;
using Domain = TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Migrations;

namespace TFG.Infrastructure.Mappers
{
    internal static class UserMapper
    {
        public static Persistence.Migrations.User ToPersistence(Domain.Entities.User domain)
        {
            var userEntity = new Persistence.Migrations.User
            {
                Id = domain.Id,
                UserInfo = new Persistence.Migrations.UserInfo
                {
                    UserId = domain.Id,
                    PreferredLanguage = domain.UserInfo.PreferredLanguage,
                    AnnualConcertAttendance = domain.UserInfo.AnnualConcertAttendance,
                    UserInfoMusicalGenres = domain.UserInfo.MusicalGenres
                        .Select(g => new UserInfoMusicalGenre
                        {
                            UserId = domain.Id,
                            MusicalGenreId = g.Id   
                        })
                        .ToList()
                }
            };

            return userEntity;
        }
    }

}
