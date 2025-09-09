using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.RNG
{
    public interface IRng
    {
        int NextInt(int minInclusive, int maxInclusive);
        double NextDouble();
    }
}
