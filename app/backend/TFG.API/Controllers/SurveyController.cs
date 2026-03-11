using Microsoft.AspNetCore.Mvc;
using TFG.Application.Interfaces.Surveys;

namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/surveys")]
    public class SurveysController : ControllerBase
    {
        private readonly IGetSurveyIntroUseCase _getSurveyIntro;

        public SurveysController(IGetSurveyIntroUseCase getSurveyIntro)
        {
            _getSurveyIntro = getSurveyIntro;
        }

        [HttpGet("{surveyId}/intro")]
        public async Task<IActionResult> GetIntro(int surveyId)
        {
            var response = await _getSurveyIntro.ExecuteAsync(surveyId);

            return Ok(response);
        }
    }
}
