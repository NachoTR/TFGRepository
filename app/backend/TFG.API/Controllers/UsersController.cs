using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TFG.API.Utils;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.UseCases;
using TFG.Application.UseCases;
using TFG.Domain.Entities;


namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/users")]
    public class UsersController : ControllerBase
    {
        private readonly ICreateUserUseCase _createUser;
        private readonly IFindUserByIdUseCase _findUserById;
        private readonly IUpdateUserUseCase _updateUser;
        private readonly IDeleteUserUseCase _deleteUser;

        public UsersController(ICreateUserUseCase createUser, IFindUserByIdUseCase findUserById, IUpdateUserUseCase updateUser, IDeleteUserUseCase deleteUser)
        {
            _createUser = createUser;
            _findUserById = findUserById;
            _deleteUser = deleteUser;
            _updateUser = updateUser;
        }

        /// <summary>
        /// Allows to create an user, returning its GUID/UUID to the client side.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
        {
            var res = await _createUser.ExecuteAsync(request);

            return CreatedAtAction(
              nameof(GetById),           
              new { id = res.Id },       
              res
           );
        }

        /// <summary>
        /// Allows to find a user by its GUID/UUID, returning it if its stored in the database.
        /// </summary>
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(string id)
        {

            Guid guid = GuidParser.ParseOrThrow(id);

            var response = await _findUserById.ExecuteAsync(guid);

            return Ok(response);
        }

        [HttpPatch("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateUserRequest request)
        {

            Guid guid = GuidParser.ParseOrThrow(id);

            await _updateUser.ExecuteAsync(guid, request);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {

            Guid guid = GuidParser.ParseOrThrow(id);

            await _deleteUser.ExecuteAsync(guid);

            return NoContent();
        }

    }
}
