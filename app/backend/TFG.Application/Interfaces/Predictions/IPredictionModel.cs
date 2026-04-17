using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities.Enums;

namespace TFG.Application.Interfaces.Predictions
{
    // ── Lightweight data carriers passed to every model ──────────────────────

    // One observed preference: user u ranked audio a as position rank (1–4).
    public record RankingEntry(Guid UserId, int SurveyId, int AudioId, int Rank);

    // Metadata about an audio file.
    public record AudioInfo(int AudioId, int SurveyId, int? RoomId, int GenreId);

    // Acoustic properties of a room (features used by RankNet).
    public record RoomInfo(int RoomId, double TRmid, double Gmid, double LF);

    // Contract every prediction algorithm must implement.
    //
    // Models live in the Infrastructure layer; this interface belongs to
    // Application so use cases can depend on it without knowing the implementation.
    //
    // Evaluation follows a leave-one-out approach:
    // trainingRankings contains ALL rankings EXCEPT those
    // of (targetUserId, targetSurveyId), so the algorithm never sees the
    // answer it is trying to predict.
    public interface IPredictionModel
    {
        PredictionAlgorithm Algorithm { get; }

        // Returns a mapping audioId → predicted rank (1–4) for the four audios
        // in the target survey.  Ties are broken arbitrarily but deterministically.
        // Returns null when there is insufficient training data to make any
        // prediction (e.g., zero completed surveys in the training set).
        Dictionary<int, int>? PredictRanking(
            Guid targetUserId,
            int targetSurveyId,
            IReadOnlyList<int> surveyAudioIds,   // the 4 audio IDs for the target survey
            IReadOnlyList<RankingEntry> trainingRankings, // leave-one-out training set
            IReadOnlyList<AudioInfo> audios,
            IReadOnlyList<RoomInfo> rooms);
    }
}
