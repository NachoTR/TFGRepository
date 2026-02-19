using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Entities.Enums;

namespace TFG.Infrastructure.Persistence.Converters
{
    internal class AnnualConcertAttendanceConverter : ValueConverter<AnnualConcertAttendance, string>
    {
        public AnnualConcertAttendanceConverter()
           : base(
                 v => ConvertToString(v),
                 v => ConvertToEnum(v))
        {
        }

        private static string ConvertToString(AnnualConcertAttendance value)
        {
            return value == AnnualConcertAttendance.Zero ? "zero" :
                   value == AnnualConcertAttendance.OneToTwo ? "one_to_two" :
                   value == AnnualConcertAttendance.ThreeToFive ? "three_to_five" :
                   value == AnnualConcertAttendance.MoreThanFive ? "more_than_five" :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }

        private static AnnualConcertAttendance ConvertToEnum(string value)
        {
            return value == "zero" ? AnnualConcertAttendance.Zero :
                   value == "one_to_two" ? AnnualConcertAttendance.OneToTwo :
                   value == "three_to_five" ? AnnualConcertAttendance.ThreeToFive :
                   value == "more_than_five" ? AnnualConcertAttendance.MoreThanFive :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }
    }
}
