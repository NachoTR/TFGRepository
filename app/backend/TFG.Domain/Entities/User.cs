using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities
{
    public class User
    {
        public Guid Id { get; private set; }

        public UserInfo UserInfo { get; private set; }

        public User(Guid id)
        {
            Id = id;
            UserInfo = new UserInfo(id); // Initialize
        }
    }
}
