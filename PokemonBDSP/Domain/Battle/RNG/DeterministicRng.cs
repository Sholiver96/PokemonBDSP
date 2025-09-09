using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.RNG
{
    public class DeterministicRng : IRng
    {
        private readonly Random _random;
        public DeterministicRng(int seed) => _random = new Random(seed);
        public int NextInt(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
        public double NextDouble() => _random.NextDouble();

    }
}
