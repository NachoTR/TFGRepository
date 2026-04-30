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

        public string TitleEs { get; private set; } = null!;
        public string TitleEn { get; private set; }
        public string TitleVa { get; private set; }

        // Musical genre associated with this survey.
        public int MusicalGenreId { get; private set; }
        public MusicalGenre MusicalGenre { get; private set; } = null!;

        // Audios that are part of the survey.
        private readonly List<Audio> _Audios = new();
        public IReadOnlyCollection<Audio> Audios => _Audios.AsReadOnly();

        // User participations in this survey.
        private readonly List<UserSurvey> _userSurveys = new();
        public IReadOnlyCollection<UserSurvey> UserSurveys => _userSurveys.AsReadOnly();

        private Survey() { } // EF Core

        public Survey(int id,string titleEs, string titleEn, string titleVa ,int musicalGenreId)
        {
            Id = id;
            TitleEs = titleEs;
            TitleEn = titleEn;
            TitleVa = titleVa;
            MusicalGenreId = musicalGenreId;
        }

        public void AddAudio(Audio audio)
        {
            if (audio.SurveyId != Id)
                throw new InvalidOperationException("Audio belongs to a different survey.");

            _Audios.Add(audio);
        }

        public void SetMusicalGenre(MusicalGenre musicalGenre)
        {
            MusicalGenre = musicalGenre;
            MusicalGenreId = musicalGenre.Id;
        }
    }
}
