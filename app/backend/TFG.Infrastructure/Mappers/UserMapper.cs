using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Persistence = TFG.Infrastructure.Persistence.Entities;
using Domain = TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Entities;

namespace TFG.Infrastructure.Mappers
{
    internal static class UserMapper
    {
        public static Persistence.Entities.User ToPersistence(Domain.Entities.User domain)
        {
            var userEntity = new Persistence.Entities.User
            {
                Id = domain.Id,
                UserInfo = new Persistence.Entities.UserInfo
                {
                    UserId = domain.Id,
                    PreferredLanguage = domain.UserInfo.PreferredLanguage,
                    AnnualConcertAttendance = domain.UserInfo.AnnualConcertAttendance,
                    ListeningMethod = domain.UserInfo.ListeningMethod,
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

        public static Domain.Entities.User ToDomain(Persistence.Entities.User persistence)
        {
            var user = new Domain.Entities.User(
              persistence.Id,
              persistence.UserInfo.PreferredLanguage,
              persistence.UserInfo.AnnualConcertAttendance,
              persistence.UserInfo.ListeningMethod
            );

            var genres = persistence.UserInfo.UserInfoMusicalGenres
                .Select(x => new Domain.Entities.MusicalGenre(
                    x.MusicalGenre.Id,
                    x.MusicalGenre.MusicalGenreName
                ));

            
            user.UserInfo.AddMultipleGenres(genres);
            
            return user;
        }
    }

}
