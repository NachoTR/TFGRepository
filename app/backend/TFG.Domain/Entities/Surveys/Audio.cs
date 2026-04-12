using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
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

        private Audio() { } // EF Core

        public Audio(int id, int surveyId, string filePath, int? roomId = null)
        { 
            Id = id;
            SurveyId = surveyId;
            FilePath = filePath;
            RoomId = roomId;
        }

        public void SetRoom(Room room) {

            RoomId = room.Id;
            Room = room;
        }

        public void SetSurvey(Survey survey) {

            SurveyId = survey.Id;
            Survey = survey;
        }
    }
}
