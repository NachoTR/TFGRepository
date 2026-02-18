using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Infrastructure.Persistence.Migrations
{
    internal class User
    {
        [Key]
        public Guid Id { get; set; }

        public UserInfo UserInfo { get; set; } = null!;
    }
}
