using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Application.DTOs.APIs.Requests;
using TFG.Application.DTOs.APIs.Responses;
using TFG.Application.Exceptions;
using TFG.Application.HttpExceptionMessages;
using TFG.Application.Interfaces.Predictions;
using TFG.Application.Interfaces.UseCases.Surveys;
using TFG.Application.Mappers;
using TFG.Domain.Entities.Surveys;
using TFG.Domain.Interfaces;
using TFG.Domain.Services;

namespace TFG.Application.UseCases.Surveys
{
    public class RecordChoiceUseCase : IRecordChoiceUseCase
    {
        private readonly IUserSurveyRepository _userSurveyRepository;
        private readonly ISurveyRepository _surveyRepository;
        private readonly IUserRepository _userRepository;
        private readonly IPredictionLogRepository _predictionLogRepository;

        // All registered prediction models 
        private readonly IEnumerable<IPredictionModel> _models;

        public RecordChoiceUseCase(
                IUserSurveyRepository userSurveyRepository,
                ISurveyRepository surveyRepository,
                IUserRepository userRepository,
                IPredictionLogRepository predictionLogRepository,
                IEnumerable<IPredictionModel> models
            )
        {

            _userSurveyRepository = userSurveyRepository;
            _surveyRepository = surveyRepository;
            _userRepository = userRepository;
            _predictionLogRepository = predictionLogRepository;
            _models = models;
        }

        public async Task<bool> ExecuteAsync(int surveyId, RecordChoiceRequest request)
        {
            var survey = await _surveyRepository.GetByIdAsync(surveyId)
                            ?? throw SurveyHttpExceptionMessages.NotFound();

            Guid.TryParse(request.UserId, out var guid);

            var user = await _userRepository.GetByIdAsync(guid)
                            ?? throw UserHttpExceptionMessages.NotFound();

            var userSurvey = await _userSurveyRepository.GetByIdAsync(guid, surveyId);

            if (userSurvey == null || userSurvey.Status == Domain.Entities.Enums.SurveyStatus.NotCompleted ||
                userSurvey.Status == Domain.Entities.Enums.SurveyStatus.Completed)
            {
                throw SurveyHttpExceptionMessages.NotStarted();
            }

            // Record the user's choice for the current comparison
            bool finished = userSurvey.RecordChoice(request.PreferRight);

            await _userSurveyRepository.UpdateAsync(userSurvey);

            // On completion: run leave-one-out evaluation for every model 
            if (finished && userSurvey.Rankings.Any())
            {
                await LogPredictionsAsync(guid, surveyId, userSurvey, survey);
            }

            return finished;
        }

        private async Task LogPredictionsAsync(
            Guid guid, int surveyId,
            UserSurvey userSurvey, Survey survey)
        {
            // Actual ranking produced by the user (audioId → rank 1–4) (domain where 1 = best)
            var actualDomain = userSurvey.Rankings
                .ToDictionary(r => r.AudioId, r => r.Position);

            // Convert to model ranking (where 4 = best)
            var actualModelFormat = PredictionMetricsService.ConvertDomainToModelRanking(actualDomain);

            // All rankings across all users except (this user, this survey)
            // → leave-one-out training set
            var allRankingsDomain = (await _userSurveyRepository.GetAllRankingsAsync())
                .Where(r => !(r.UserId == guid && r.SurveyId == surveyId))
                .Select(r => new RankingEntry(r.UserId, r.SurveyId, r.AudioId, r.Position))
                .ToList();

            // Convert to model format (where 4 = best)
            var allRankings = allRankingsDomain
            .Select(r => new RankingEntry(
                r.UserId,
                r.SurveyId,
                r.AudioId,
                PredictionMetricsService.ConvertDomainRankToModelRank(r.Rank)
            ))
            .ToList();

            // Build audio and room helpers
            var allSurveys = (await _surveyRepository.GetAllAsync()).ToList();
            var audios = allSurveys
                .SelectMany(s => s.Audios, (s, a) => new { s, a })
                .Select(x => new AudioInfo(
                    x.a.Id,
                    x.a.SurveyId,
                    x.a.RoomId,
                    x.s.MusicalGenreId
                ))
                .Distinct()
                .ToList();
            var rooms = allSurveys
                .SelectMany(s => s.Audios)
                .Where(a => a.Room != null)
                .Select(a => new RoomInfo(
                    a.Room!.Id,
                    (double)a.Room.TRmid,
                    (double)a.Room.Gmid,
                    (double)a.Room.LF))
                .DistinctBy(r => r.RoomId)
                .ToList();

            var surveyAudioIds = survey.Audios.Select(a => a.Id).ToList();
            string actualJson = SerializeRanking(actualModelFormat);

            foreach (var model in _models)
            {
                var predicted = model.PredictRanking(
                    guid, surveyId, surveyAudioIds,
                    allRankings, audios, rooms);

                if (predicted == null) continue; // insufficient data

                string predictedJson = SerializeRanking(predicted);

                double mae = PredictionMetricsService.ComputeMae(predicted, actualModelFormat);
                double spearman = PredictionMetricsService.ComputeSpearman(predicted, actualModelFormat);
                double kendall = PredictionMetricsService.ComputeKendallTau(predicted, actualModelFormat);
                bool top1 = PredictionMetricsService.ComputeTop1(predicted, actualModelFormat);

                // Exclude first-survey-per-user logs from the baseline MAE.
                // Those logs have artificially low MAE (cold-start colMean predictions),
                // which would make deltaMae appear positive even when the model is
                // genuinely improving.
                double? prevAvgMae = await _predictionLogRepository
                    .GetAverageMaeAsync(surveyId, model.Algorithm, excludeFirstSurveyPerUser: true);
                double? deltaMae = prevAvgMae.HasValue ? mae - prevAvgMae.Value : null;

                var log = new PredictionLog(
                    guid, surveyId, model.Algorithm,
                    predictedJson, actualJson,
                    mae, spearman, kendall, top1, deltaMae);

                await _predictionLogRepository.AddAsync(log);
            }
        }

        private static string SerializeRanking(Dictionary<int, int> ranking)
            => JsonSerializer.Serialize(
                   ranking.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));
    }
}
