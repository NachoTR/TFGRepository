using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Surveys
{
    // Represents an audio file belonging to a survey.
    public class Audio
    {
        public int Id { get; private set; }

        // Survey to which this audio belongs.
        public int SurveyId { get; private set; }
        public Survey Survey { get; private set; } = null!;

        // Associated acoustic room (required only if IsOriginal = false).
        public int? RoomId { get; private set; }
        public Room? Room { get; private set; }

        // Storage path.
        public string FilePath { get; private set; } = null!;

        // Indicates whether this is the original reference audio.
        public bool IsOriginal { get; private set; }

        private Audio() { } // EF Core

        public Audio(int id, int surveyId, string filePath, bool isOriginal, int? roomId = null)
        {
            if (!isOriginal && roomId is null)
                throw new ArgumentException("Original audio must have a Room.");

            if (isOriginal && roomId is not null)
                throw new ArgumentException("Processed audio cannot have a Room.");

            Id = id;
            SurveyId = surveyId;
            FilePath = filePath;
            IsOriginal = isOriginal;
            RoomId = roomId;
        }
    }
}
