using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace TFG.Application.DTOs.APIs.Responses
{
    public class CreateUserResponse
    {
        [JsonPropertyName("userId")]
        public Guid Id { get; set; }
    }
}
