using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Migrations.Enums;

namespace TFG.Infrastructure.Persistence.Converters
{
    internal class PreferredLanguageConverter : ValueConverter<PreferredLanguage, string>
    {
        public PreferredLanguageConverter()
             : base(
                 v => ConvertToString(v),
                 v => ConvertFromString(v))
        {
        }

        private static string ConvertToString(PreferredLanguage value)
        {
            return value == PreferredLanguage.En ? "en" :
                   value == PreferredLanguage.Es ? "es" :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }

        private static PreferredLanguage ConvertFromString(string value)
        {
            return value == "en" ? PreferredLanguage.En :
                   value == "es" ? PreferredLanguage.Es :
                   throw new ArgumentOutOfRangeException(nameof(value), value, null);
        }
    }
}

    

