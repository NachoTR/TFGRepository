using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;

namespace TFG.Domain.Interfaces
{
    public interface IMusicalGenreRepository
    {
        Task<IEnumerable<MusicalGenre>> GetAllAsync();
        Task<IEnumerable<MusicalGenre>> GetByNamesAsync(IEnumerable<string> names);
    }
}
