using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.UseCases;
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

            var user = await _userRepository.GetByIdAsync(id)
                         ?? throw UserHttpExceptionMessages.NotFound();

            await _userRepository.DeleteAsync(id);
           
        }
    }
}
