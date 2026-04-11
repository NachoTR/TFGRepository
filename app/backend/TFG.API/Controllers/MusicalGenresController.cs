using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TFG.Application.Interfaces.UseCases;


namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/musical-genres")]
    public class MusicalGenresController : ControllerBase
    {
        private readonly IObtainAllMusicalGenresUseCase _obtainAllMusicalGenres;

        public MusicalGenresController(IObtainAllMusicalGenresUseCase obtainAllMusicalGenres)
        {
            _obtainAllMusicalGenres = obtainAllMusicalGenres;
        }
         
        /// <summary>
        /// Obtain all musical genre names in a list.
        /// </summary>
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var genres = await _obtainAllMusicalGenres.ExecuteAsync();
            return Ok(genres); // list of MusicalGenreResponse
        }
    }
}
