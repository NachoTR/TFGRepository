using Microsoft.AspNetCore.Mvc;
using TFG.API.Utils;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Domain.Entities;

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
        public async Task<IActionResult> GetNextComparison(int surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            var response = await _getNextComparison.ExecuteAsync(guid, surveyId);
            return Ok(response);
        }

        [HttpPost("{surveyId}/record-choice")]
        public async Task<IActionResult> RecordChoice(int surveyId, [FromBody] RecordChoiceRequest request)
        {
            Guid guid = GuidParser.ParseOrThrow(request.UserId);

            bool finished = await _recordChoice.ExecuteAsync(surveyId, request);
            return Ok(finished);
        }

        [HttpPost("{surveyId}/go-back")]
        public async Task<IActionResult> GoBack(int surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            await _goBack.ExecuteAsync(guid,surveyId);
            return NoContent();
        }

        [HttpDelete("{surveyId}/progress")]
        public async Task<IActionResult> CancelProgress(int surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            await _cancelProgress.ExecuteAsync(guid,surveyId);
            return NoContent();
        }

        [HttpGet("get-user-survey-statuses/{userId}")]
        public async Task<IActionResult> GetUserSurveyStatuses(string userId)
        {

            Guid guid = GuidParser.ParseOrThrow(userId);

            var response = await _getUserSurveyStatusesUseCase.ExecuteAsync(guid);
            return Ok(response);
        }

    }
}
