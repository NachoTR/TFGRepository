using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;
using TFG.Domain.Entities.Surveys;

namespace TFG.Domain.Interfaces
{
    public interface IPredictionLogRepository
    {
        Task AddAsync(PredictionLog log);

        // Returns every log for a given algorithm, optionally capped to entries
        // created on or before <paramref name="before"/> and/or where the number
        // of distinct users up to that point is ≤ <paramref name="maxUsers"/>.
        Task<IEnumerable<PredictionLog>> GetByAlgorithmAsync(
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null);

        // Returns every log for a specific survey + algorithm combination.
        // Used to build <see cref="TFG.Application.DTOs.SurveyStats"/>.
        Task<IEnumerable<PredictionLog>> GetBySurveyAndAlgorithmAsync(
            int surveyId,
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null);

        // Returns the average MAE across all existing logs for the given
        // (survey, algorithm) pair. Used to compute DeltaMae at log-creation time.
        // Returns null when no prior log exists.
        Task<double?> GetAverageMaeAsync(int surveyId, PredictionAlgorithm algorithm, bool excludeFirstSurveyPerUser = false);

        // Returns the most recent log for every (userId, surveyId) combination
        // for the given algorithm. Used for model-quality snapshots (avoids
        // double-counting users who repeated a survey).
        Task<IEnumerable<PredictionLog>> GetLatestPerUserSurveyAsync(
            PredictionAlgorithm algorithm,
            DateTime? before = null,
            int? maxUsers = null,
            bool excludeFirstSurveyPerUser = false);
        
        // Returns the latest log for a specific (user, survey, algorithm) triple.
        Task<PredictionLog?> GetLatestAsync(
            Guid userId, int surveyId, PredictionAlgorithm algorithm);

        // Returns the most recent logs per (userId, surveyId) for a given survey.
        // Used inside <see cref="GetUserSurveyStatusesUseCase"/> to compute the
        // per-survey scoring formula.
        Task<IEnumerable<PredictionLog>> GetLatestPerUserForSurveyAsync(int surveyId, bool excludeFirstSurveyPerUser = false);
    }
}
