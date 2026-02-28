using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Mappers;
using TFG.Infrastructure.Persistence.Entities;

namespace TFG.Infrastructure.Persistence.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Domain.Entities.User user)
        {
            var entity = UserMapper.ToPersistence(user);

            await _context.Users.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<Domain.Entities.User?> GetByIdAsync(Guid id)
        {
            var user = await _context.Users
              .Include(u => u.UserInfo)
               .ThenInclude(ui => ui.UserInfoMusicalGenres)
                .ThenInclude(uimg => uimg.MusicalGenre)
              .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
                return null;
            

            return UserMapper.ToDomain(user);


        }

        public async Task UpdateAsync(Domain.Entities.User user)
        {
            var entity = await _context.Users
                .Include(u => u.UserInfo)
                .ThenInclude(ui => ui.UserInfoMusicalGenres)
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            if (entity == null)
            {
                throw new EntityNotFoundException("User with id: " + user.Id + "was not found");
            }

            // Map simple fields
            entity.UserInfo.PreferredLanguage = user.UserInfo.PreferredLanguage;
            entity.UserInfo.AnnualConcertAttendance = user.UserInfo.AnnualConcertAttendance;
            entity.UserInfo.ListeningMethod = user.UserInfo.ListeningMethod;

            // Sync genres (infra concern only)
            entity.UserInfo.UserInfoMusicalGenres.Clear();

            foreach (var genre in user.UserInfo.MusicalGenres)
            {
                entity.UserInfo.UserInfoMusicalGenres.Add(new UserInfoMusicalGenre
                {
                    UserId = user.Id,
                    MusicalGenreId = genre.Id
                });
            }

            await _context.SaveChangesAsync();
        }
    }

}
