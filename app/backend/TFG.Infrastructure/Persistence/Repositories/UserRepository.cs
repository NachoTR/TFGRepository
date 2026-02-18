using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Interfaces;
using TFG.Infrastructure.Mappers;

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
            var entity = UserMapper.ToPersistence(user);

            await _context.Users.AddAsync(entity);
            await _context.SaveChangesAsync();
        }
    }

}
