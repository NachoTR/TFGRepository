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

        // Audios that are part of the survey.
        private readonly List<Audio> _Audios = new();
        public IReadOnlyCollection<Audio> Audios => _Audios.AsReadOnly();

        // User participations in this survey.
        private readonly List<UserSurvey> _userSurveys = new();
        public IReadOnlyCollection<UserSurvey> UserSurveys => _userSurveys.AsReadOnly();

        //Obtains the original audio of the survey.
        public Audio OriginalAudio() { return this.Audios.FirstOrDefault(a => a.IsOriginal); }

        private Survey() { } // EF Core

        public Survey(int id,string title, int musicalGenreId)
        {
            Id = id;
            Title = title;
            MusicalGenreId = musicalGenreId;
        }
    }
}
