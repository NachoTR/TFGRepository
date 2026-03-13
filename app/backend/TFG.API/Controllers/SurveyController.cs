using Microsoft.AspNetCore.Mvc;
using TFG.Application.DTOs.Requests;
using TFG.Application.Interfaces.Surveys;

namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/surveys")]
    public class SurveysController : ControllerBase
    {
        private readonly IGetSurveyIntroUseCase _getSurveyIntro;
        private readonly IGetNextComparisonUseCase _getNextComparison;
        private readonly IRecordChoiceUseCase _recordChoice;
        private readonly IGoBackUseCase _goBack;
        private readonly ICancelProgressUseCase _cancelProgress;

        public SurveysController(
            IGetSurveyIntroUseCase getSurveyIntro, 
            IGetNextComparisonUseCase getNextComparison,
            IRecordChoiceUseCase recordChoice,
            IGoBackUseCase goBack,
            ICancelProgressUseCase cancelProgress)
        {
            _getSurveyIntro = getSurveyIntro;
            _getNextComparison = getNextComparison;
            _recordChoice = recordChoice;
            _goBack = goBack;
            _cancelProgress = cancelProgress;
        }

        [HttpGet("{surveyId}/intro")]
        public async Task<IActionResult> GetIntro(int surveyId)
        {
            var response = await _getSurveyIntro.ExecuteAsync(surveyId);

            return Ok(response);
        }

        [HttpPost("{surveyId}/next-comparison")]
        public async Task<IActionResult> GetNextComparison(int surveyId, [FromBody] GetNextComparisonRequest request)
        {
            var response = await _getNextComparison.ExecuteAsync(request.UserId, surveyId);
            return Ok(response);
        }

        [HttpPost("{surveyId}/record-choice")]
        public async Task<IActionResult> RecordChoice(int surveyId, [FromBody] RecordChoiceRequest request)
        {
            bool finished = await _recordChoice.ExecuteAsync(surveyId, request);
            return Ok(finished);
        }

        [HttpPost("{surveyId}/go-back")]
        public async Task<IActionResult> GoBack(int surveyId, [FromBody] GoBackRequest request)
        {
            var response = await _goBack.ExecuteAsync(surveyId, request);
            return Ok(response);
        }

        [HttpDelete("{surveyId}/progress")]
        public async Task<IActionResult> CancelProgress(int surveyId, [FromBody] CancelProgressRequest request)
        {
            await _cancelProgress.ExecuteAsync(surveyId, request);
            return NoContent();
        }
    }
}
