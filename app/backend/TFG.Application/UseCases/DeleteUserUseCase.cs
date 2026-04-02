using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces;
using TFG.Domain.Exceptions;
using TFG.Domain.Interfaces;

namespace TFG.Application.UseCases
{
    public class DeleteUserUseCase : IDeleteUserUseCase
    {
        private readonly IUserRepository _userRepository;
        
        public DeleteUserUseCase(
            IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        public async Task ExecuteAsync(Guid id)
        {

            var user = await _userRepository.GetByIdAsync(id);

            if (user == null)
                throw new HttpException(404, "User not found", "The user with the id " + id + " was not found", "USER_NOT_FOUND");

            try
            {
                await _userRepository.DeleteAsync(id);
            }
            catch (EntityNotFoundException)
            {
                throw new HttpException(
                   404,
                   "User not found",
                   "The user does not exist.",
                   "USER_NOT_FOUND"
               );
            }
        }
    }
}
