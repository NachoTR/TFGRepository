using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Migrations.Enums;

namespace TFG.Infrastructure.Persistence.Converters
{
    internal class ListeningMethodConverter : ValueConverter<ListeningMethod?, string?>
    {
        public ListeningMethodConverter()
            : base(
                v => ConvertToString(v),
                v => ConvertFromString(v))
        {
        }

        private static string? ConvertToString(ListeningMethod? value)
        {
            if (!value.HasValue) return null;

            return value.Value == ListeningMethod.Headphones ? "headphones" :
                   value.Value == ListeningMethod.ExternalSpeakers ? "external_speakers" :
                   value.Value == ListeningMethod.Other ? "other" :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }

        private static ListeningMethod? ConvertFromString(string? value)
        {
            if (value == null) return null;

            return value == "headphones" ? ListeningMethod.Headphones :
                   value == "external_speakers" ? ListeningMethod.ExternalSpeakers :
                   value == "other" ? ListeningMethod.Other :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }
    }
}
