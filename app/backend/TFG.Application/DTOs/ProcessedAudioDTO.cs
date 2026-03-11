using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Application.DTOs
{
    public class ProcessedAudioDto
    {
        public int AudioId { get; set; }
        public string Url { get; set; } = string.Empty;
    }
}
