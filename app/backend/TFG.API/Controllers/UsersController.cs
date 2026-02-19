using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TFG.Application.DTOs.Requests;
using TFG.Application.Interfaces;


namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/users")]
    public class UsersController : ControllerBase
    {
        private readonly ICreateUserUseCase _createUser;

        public UsersController(ICreateUserUseCase createUser)
        {
            _createUser = createUser;
        }

        /// <summary>
        /// Allows to create an user, returning its GUID/UUID to the client side.
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
        {
            var res = await _createUser.ExecuteAsync(request);
            return Ok(res);
        }
    }
}
