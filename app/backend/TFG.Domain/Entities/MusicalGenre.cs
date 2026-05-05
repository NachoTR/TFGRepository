using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities
{
    public class MusicalGenre
    {
        public int Id { get; private set; }
        public string Name { get; private set; }

        public MusicalGenre(int id, string name)
        {
            Id = id;
            Name = name;
        }

        private MusicalGenre() { } // EF Core
    }
}
