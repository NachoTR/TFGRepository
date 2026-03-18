using Microsoft.AspNetCore.Mvc;
using TFG.Application.DTOs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.Surveys;

namespace TFG.API.Controllers
{
    [ApiController]
    [Route("api/v1/surveys")]
    public class SurveysController : ControllerBase
    {
        private readonly IGetNextComparisonUseCase _getNextComparison;
        private readonly IRecordChoiceUseCase _recordChoice;
        private readonly IGoBackUseCase _goBack;
        private readonly ICancelProgressUseCase _cancelProgress;
        private readonly IGetUserSurveyStatusesUseCase _getUserSurveyStatusesUseCase;

        public SurveysController(
            IGetNextComparisonUseCase getNextComparison,
            IRecordChoiceUseCase recordChoice,
            IGoBackUseCase goBack,
            ICancelProgressUseCase cancelProgress,
            IGetUserSurveyStatusesUseCase getUserSurveyStatusesUseCase
        )
        {
            _getNextComparison = getNextComparison;
            _recordChoice = recordChoice;
            _goBack = goBack;
            _cancelProgress = cancelProgress;
            _getUserSurveyStatusesUseCase = getUserSurveyStatusesUseCase;   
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
            await _goBack.ExecuteAsync(surveyId, request);
            return NoContent();
        }

        [HttpDelete("{surveyId}/progress")]
        public async Task<IActionResult> CancelProgress(int surveyId, [FromBody] CancelProgressRequest request)
        {
            await _cancelProgress.ExecuteAsync(surveyId, request);
            return NoContent();
        }

        [HttpGet("/get-user-survey-statuses/{userId}")]
        public async Task<IActionResult> GetUserSurveyStatuses(string userId)
        {

            if (!Guid.TryParse(userId, out var guid))
            {
                throw new HttpException(
                    400,
                    "Invalid id format",
                    "The provided id is not a valid GUID.",
                    "INVALID_ID_FORMAT"
                );
            }

            var response = await _getUserSurveyStatusesUseCase.ExecuteAsync(guid);
            return Ok(response);
        }

    }
}
