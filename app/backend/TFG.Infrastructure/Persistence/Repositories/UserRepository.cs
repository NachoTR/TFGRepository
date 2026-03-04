using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;


namespace TFG.Infrastructure.Persistence.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
        }

        public async Task<User?> GetByIdAsync(Guid id)
        {
            return await _context.Users
                .Include(u => u.UserInfo)
                .ThenInclude(ui => ui.MusicalGenres)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task UpdateAsync(User user)
        {
            var entity = await _context.Users
                .Include(u => u.UserInfo)
                .ThenInclude(ui => ui.MusicalGenres)
                .FirstOrDefaultAsync(u => u.Id == user.Id);

            if (entity == null)
            {
                throw new EntityNotFoundException("User with id: " + user.Id + "was not found");
            }

            entity.UserInfo.SetAttendance(user.UserInfo.AnnualConcertAttendance);
            entity.UserInfo.SetLanguage(user.UserInfo.PreferredLanguage);

            if (entity.UserInfo.ListeningMethod != null)
            {
                entity.UserInfo.SetListeningMethod(user.UserInfo.ListeningMethod.Value);
            }

            entity.UserInfo.ReplaceGenres(user.UserInfo.MusicalGenres);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Guid id)
        {
            var entity = await _context.Users
                .Include(u => u.UserInfo)
                .ThenInclude(ui => ui.MusicalGenres)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (entity == null)
            {
                throw new EntityNotFoundException("User with id: " + id + "was not found");
            }

            await _context.Users.Where(u => u.Id == id).ExecuteDeleteAsync();

        }
    }

}
