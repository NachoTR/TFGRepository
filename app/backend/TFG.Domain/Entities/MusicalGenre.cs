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
        public string NameEs { get; private set; }
        public string NameEn { get; private set; }
        public string NameVa { get; private set; }

        public MusicalGenre(int id, string nameEs, string nameEn, string nameVa)
        {
            Id = id;
            NameEs = nameEs;
            NameEn = nameEn;
            NameVa = nameVa;
        }

        private MusicalGenre() { } // EF Core
    }
}
