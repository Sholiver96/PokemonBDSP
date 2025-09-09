using PokemonBDSP.Domain.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Infrastructure.Dex
{
    public interface IPokedexRepository
    {
        IReadOnlyDictionary<string, Species> Species { get; }
        IReadOnlyDictionary<string, Move> Moves { get; }
        IReadOnlyDictionary<string, Nature> Natures { get; }
        IReadOnlyDictionary<string, Ability> Abilities { get; }
        IReadOnlyDictionary<string, Item> Items { get; }
    }
}
