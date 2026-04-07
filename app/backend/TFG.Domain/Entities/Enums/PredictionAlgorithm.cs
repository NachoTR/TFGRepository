using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TFG.Domain.Entities.Enums
{
    // Identifies every prediction variant. SVD_k1..SVD_k5 share the same
    // algorithm but use a different number of singular values (k = enum value).
    public enum PredictionAlgorithm
    {
        Svd_k1 = 1,
        Svd_k2 = 2,
        Svd_k3 = 3,
        Svd_k4 = 4,
        Svd_k5 = 5,
        SvdFunk = 10,
        RankNet = 20
    }
}
