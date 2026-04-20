using Microsoft.AspNetCore.Mvc;
using TFG.API.Utils;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.Exceptions;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Surveys;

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
        private readonly IGetSurveyAudioUrlsUseCase _getSurveyAudioUrlsUseCase;

        public SurveysController(
            IGetNextComparisonUseCase getNextComparison,
            IRecordChoiceUseCase recordChoice,
            IGoBackUseCase goBack,
            ICancelProgressUseCase cancelProgress,
            IGetUserSurveyStatusesUseCase getUserSurveyStatusesUseCase,
            IGetSurveyAudioUrlsUseCase getSurveyAudioUrlsUseCase

        )
        {
            _getNextComparison = getNextComparison;
            _recordChoice = recordChoice;
            _goBack = goBack;
            _cancelProgress = cancelProgress;
            _getUserSurveyStatusesUseCase = getUserSurveyStatusesUseCase;
            _getSurveyAudioUrlsUseCase = getSurveyAudioUrlsUseCase;
        }

        [HttpPost("{surveyId}/next-comparison")]
        public async Task<IActionResult> GetNextComparison(string surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            int parsedSurveyId = ParseintOrThrow(surveyId);

            var response = await _getNextComparison.ExecuteAsync(guid, parsedSurveyId);
            return Ok(response);
        }

        [HttpPost("{surveyId}/record-choice")]
        public async Task<IActionResult> RecordChoice(string surveyId, [FromBody] RecordChoiceRequest request)
        {
            Guid guid = GuidParser.ParseOrThrow(request.UserId);

            int parsedSurveyId = ParseintOrThrow(surveyId);

            bool finished = await _recordChoice.ExecuteAsync(parsedSurveyId, request);
            return Ok(finished);
        }

        [HttpPost("{surveyId}/go-back")]
        public async Task<IActionResult> GoBack(string surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            int parsedSurveyId = ParseintOrThrow(surveyId);

            await _goBack.ExecuteAsync(guid, parsedSurveyId);
            return NoContent();
        }

        [HttpDelete("{surveyId}/progress")]
        public async Task<IActionResult> CancelProgress(string surveyId, [FromBody] string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            int parsedSurveyId = ParseintOrThrow(surveyId);

            await _cancelProgress.ExecuteAsync(guid, parsedSurveyId);
            return NoContent();
        }

        [HttpGet("get-user-survey-statuses/{userId}")]
        public async Task<IActionResult> GetUserSurveyStatuses(string userId)
        {
            Guid guid = GuidParser.ParseOrThrow(userId);

            var response = await _getUserSurveyStatusesUseCase.ExecuteAsync(guid);
            return Ok(response);
        }

        [HttpGet("{surveyId}/audio-urls")]
        public async Task<IActionResult> GetSurveyAudioUrls(string surveyId)
        {
            int parsedSurveyId = ParseintOrThrow(surveyId);

            var response = await _getSurveyAudioUrlsUseCase.ExecuteAsync(parsedSurveyId);
            return Ok(response);
        }

        public static int ParseintOrThrow(string id)
        {
            if (!int.TryParse(id, out var intId))
            {
                throw new HttpException(
                    400,
                    "Invalid survey id",
                    $"The survey id {id} is invalid. Use a non negative whole number.",
                    "INVALID_SURVEY_ID"
                );
            }

            return intId;

        }

    }
}