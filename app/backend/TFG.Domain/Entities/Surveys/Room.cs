using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Surveys
{
    // Represents an acoustic room configuration.
    // Multiple audios can share the same room.
    public class Room
    {
        public int Id { get; private set; }

        // Human-readable room name.
        public string Name { get; private set; } = null!;

        // Mid-frequency reverberation time (seconds).
        public decimal TRmid { get; private set; }

        // Mid-frequency strength (dB).
        public decimal Gmid { get; private set; }

        // Lateral Fraction.
        public decimal LF { get; private set; }

        private Room() { } // EF Core

        public Room(int id,string name, decimal trmid, decimal gmid, decimal lf)
        {
            Id = id;
            Name = name;
            TRmid = trmid;
            Gmid = gmid;
            LF = lf;
        }
    }
}
