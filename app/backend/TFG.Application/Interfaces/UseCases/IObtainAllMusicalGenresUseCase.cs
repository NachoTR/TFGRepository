using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Application.DTOs.Responses;

namespace TFG.Application.Interfaces.UseCases
{

    public interface IObtainAllMusicalGenresUseCase
    {
        Task<ObtainAllMusicalGenresResponse> ExecuteAsync();
    }


}
