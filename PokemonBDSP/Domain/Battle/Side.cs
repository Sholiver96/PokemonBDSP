using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle.Runtime;

namespace PokemonBDSP.Domain.Battle
{
    public sealed class Side
    {
        public string Name { get; }
        public BattlePokemon Active { get; }
        public IController Controller { get; }
        public Side(string name, BattlePokemon active, IController controller)
        {
            Name = name;
            Active = active;
            Controller = controller;
        }
        public bool IsFainted => Active.CurrentHP <= 0;
    }
}
