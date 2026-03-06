using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Surveys
{
    // Represents a predefined survey.
    // Users rank processed audios through iterative pairwise comparisons.
    public class Survey
    {
        public int Id { get; private set; }

        public string Title { get; private set; } = null!;

        // Musical genre associated with this survey.
        public int MusicalGenreId { get; private set; }
        public MusicalGenre MusicalGenre { get; private set; } = null!;

        // Original reference audio (not used in ranking logic).
        public int OriginalAudioId { get; private set; }
        public Audio OriginalAudio { get; private set; } = null!;

        // Processed audios that participate in ranking.
        private readonly List<Audio> _processedAudios = new();
        public IReadOnlyCollection<Audio> ProcessedAudios => _processedAudios.AsReadOnly();

        private Survey() { } // EF Core

        public Survey(int id,string title, int musicalGenreId, int originalAudioId)
        {
            Id = id;
            Title = title;
            MusicalGenreId = musicalGenreId;
            OriginalAudioId = originalAudioId;
        }
    }
}
