using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Domain.Entities
{
    public class UserInfo
    {
        public Guid UserId { get; private set; }
        public PreferredLanguage PreferredLanguage { get; private set; } 

        private readonly List<MusicalGenre> _musicalGenres = new();
        public IReadOnlyCollection<MusicalGenre> MusicalGenres => _musicalGenres.AsReadOnly();

        public UserInfo(Guid userId, PreferredLanguage language)
        {
            UserId = userId;
            PreferredLanguage = language;
        }
        
        private UserInfo() { } // EF Core

        // Methods to manage genres

        public void AddGenre(MusicalGenre genre) => _musicalGenres.Add(genre);

        public void AddMultipleGenres(IEnumerable<MusicalGenre> genres) => _musicalGenres.AddRange(genres);

        public void ReplaceGenres(IEnumerable<MusicalGenre> genres)
        {
            _musicalGenres.Clear();
            _musicalGenres.AddRange(genres);
        }

        public void ClearGenres() => _musicalGenres.Clear();

        // Methods to set properties
        public void SetLanguage(PreferredLanguage language) => PreferredLanguage = language;
       
    }

   
}
