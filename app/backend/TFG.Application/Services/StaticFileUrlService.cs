using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.Services
{
    public static class StaticFileUrlService
    {
        private static string _baseUrl = "http://localhost:5000";

        public static void Configure(IConfiguration configuration)
        {
            _baseUrl = configuration["App:BaseUrl"] ?? _baseUrl;
        }

        public static string GetAudioUrl(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return "";

            return $"{_baseUrl.TrimEnd('/')}/api/v1/audios/{relativePath.TrimStart('/')}";
        }

    }
}
