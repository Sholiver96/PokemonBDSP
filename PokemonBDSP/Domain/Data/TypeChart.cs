using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Data
{
    public static class TypeChart
    {
        public static readonly double[,] Chart = new double[18, 18];
        static TypeChart()
        {
            for (int a = 0; a < 18; a++)
                for (int d = 0; d < 18; d++)
                    Chart[a, d] = 1.0;

            Set(PokeType.Normal, PokeType.Rock, 0.5);
            Set(PokeType.Normal, PokeType.Ghost, 0.0);
            Set(PokeType.Normal, PokeType.Steel, 0.5);

            Set(PokeType.Fire, PokeType.Fire, 0.5);
            Set(PokeType.Fire, PokeType.Water, 0.5);
            Set(PokeType.Fire, PokeType.Grass, 2.0);
            Set(PokeType.Fire, PokeType.Ice, 2.0);
            Set(PokeType.Fire, PokeType.Bug, 2.0);
            Set(PokeType.Fire, PokeType.Rock, 0.5);
            Set(PokeType.Fire, PokeType.Dragon, 0.5);
            Set(PokeType.Fire, PokeType.Steel, 2.0);

            Set(PokeType.Water, PokeType.Fire, 2.0);
            Set(PokeType.Water, PokeType.Water, 0.5);
            Set(PokeType.Water, PokeType.Grass, 0.5);
            Set(PokeType.Water, PokeType.Ground, 2.0);
            Set(PokeType.Water, PokeType.Rock, 2.0);
            Set(PokeType.Water, PokeType.Dragon, 2.0);

            Set(PokeType.Grass, PokeType.Fire, 0.5);
            Set(PokeType.Grass, PokeType.Water, 2.0);
            Set(PokeType.Grass, PokeType.Grass, 0.5);
            Set(PokeType.Grass, PokeType.Poison, 0.5);
            Set(PokeType.Grass, PokeType.Ground, 2.0);
            Set(PokeType.Grass, PokeType.Flying, 0.5);
            Set(PokeType.Grass, PokeType.Bug, 0.5);
            Set(PokeType.Grass, PokeType.Rock, 2.0);
            Set(PokeType.Grass, PokeType.Dragon, 0.5);
            Set(PokeType.Grass, PokeType.Steel, 0.5);

            Set(PokeType.Electric, PokeType.Water, 2.0);
            Set(PokeType.Electric, PokeType.Grass, 0.5);
            Set(PokeType.Electric, PokeType.Electric, 0.5);
            Set(PokeType.Electric, PokeType.Ground, 0.0);
            Set(PokeType.Electric, PokeType.Flying, 2.0);
            Set(PokeType.Electric, PokeType.Dragon, 0.5);

            Set(PokeType.Ice, PokeType.Fire, 0.5);
            Set(PokeType.Ice, PokeType.Water, 0.5);
            Set(PokeType.Ice, PokeType.Grass, 2.0);
            Set(PokeType.Ice, PokeType.Ice, 0.5);
            Set(PokeType.Ice, PokeType.Ground, 2.0);
            Set(PokeType.Ice, PokeType.Flying, 2.0);
            Set(PokeType.Ice, PokeType.Dragon, 2.0);
            Set(PokeType.Ice, PokeType.Steel, 0.5);

            Set(PokeType.Fighting, PokeType.Normal, 2.0);
            Set(PokeType.Fighting, PokeType.Ice, 2.0);
            Set(PokeType.Fighting, PokeType.Poison, 0.5);
            Set(PokeType.Fighting, PokeType.Flying, 0.5);
            Set(PokeType.Fighting, PokeType.Psychic, 0.5);
            Set(PokeType.Fighting, PokeType.Bug, 0.5);
            Set(PokeType.Fighting, PokeType.Rock, 2.0);
            Set(PokeType.Fighting, PokeType.Ghost, 0.0);
            Set(PokeType.Fighting, PokeType.Dark, 2.0);
            Set(PokeType.Fighting, PokeType.Steel, 2.0);
            Set(PokeType.Fighting, PokeType.Fairy, 0.5);

            Set(PokeType.Poison, PokeType.Grass, 2.0);
            Set(PokeType.Poison, PokeType.Poison, 0.5);
            Set(PokeType.Poison, PokeType.Ground, 0.5);
            Set(PokeType.Poison, PokeType.Rock, 0.5);
            Set(PokeType.Poison, PokeType.Ghost, 0.5);
            Set(PokeType.Poison, PokeType.Steel, 0.0);
            Set(PokeType.Poison, PokeType.Fairy, 2.0);

            Set(PokeType.Ground, PokeType.Fire, 2.0);
            Set(PokeType.Ground, PokeType.Grass, 0.5);
            Set(PokeType.Ground, PokeType.Electric, 2.0);
            Set(PokeType.Ground, PokeType.Poison, 2.0);
            Set(PokeType.Ground, PokeType.Flying, 0.0);
            Set(PokeType.Ground, PokeType.Bug, 0.5);
            Set(PokeType.Ground, PokeType.Rock, 2.0);
            Set(PokeType.Ground, PokeType.Steel, 2.0);

            Set(PokeType.Flying, PokeType.Grass, 2.0);
            Set(PokeType.Flying, PokeType.Electric, 0.5);
            Set(PokeType.Flying, PokeType.Fighting, 2.0);
            Set(PokeType.Flying, PokeType.Bug, 2.0);
            Set(PokeType.Flying, PokeType.Rock, 0.5);
            Set(PokeType.Flying, PokeType.Steel, 0.5);

            Set(PokeType.Psychic, PokeType.Fighting, 2.0);
            Set(PokeType.Psychic, PokeType.Poison, 2.0);
            Set(PokeType.Psychic, PokeType.Psychic, 0.5);
            Set(PokeType.Psychic, PokeType.Dark, 0.0);
            Set(PokeType.Psychic, PokeType.Steel, 0.5);

            Set(PokeType.Bug, PokeType.Fire, 0.5);
            Set(PokeType.Bug, PokeType.Grass, 2.0);
            Set(PokeType.Bug, PokeType.Fighting, 0.5);
            Set(PokeType.Bug, PokeType.Poison, 0.5);
            Set(PokeType.Bug, PokeType.Flying, 0.5);
            Set(PokeType.Bug, PokeType.Psychic, 2.0);
            Set(PokeType.Bug, PokeType.Ghost, 0.5);
            Set(PokeType.Bug, PokeType.Dark, 2.0);
            Set(PokeType.Bug, PokeType.Steel, 0.5);
            Set(PokeType.Bug, PokeType.Fairy, 0.5);

            Set(PokeType.Rock, PokeType.Fire, 2.0);
            Set(PokeType.Rock, PokeType.Ice, 2.0);
            Set(PokeType.Rock, PokeType.Fighting, 0.5);
            Set(PokeType.Rock, PokeType.Ground, 0.5);
            Set(PokeType.Rock, PokeType.Flying, 2.0);
            Set(PokeType.Rock, PokeType.Bug, 2.0);
            Set(PokeType.Rock, PokeType.Steel, 0.5);

            Set(PokeType.Ghost, PokeType.Normal, 0.0);
            Set(PokeType.Ghost, PokeType.Psychic, 2.0);
            Set(PokeType.Ghost, PokeType.Ghost, 2.0);
            Set(PokeType.Ghost, PokeType.Dark, 0.5);

            Set(PokeType.Dragon, PokeType.Dragon, 2.0);
            Set(PokeType.Dragon, PokeType.Steel, 0.5);
            Set(PokeType.Dragon, PokeType.Fairy, 0.0);

            Set(PokeType.Dark, PokeType.Fighting, 0.5);
            Set(PokeType.Dark, PokeType.Psychic, 2.0);
            Set(PokeType.Dark, PokeType.Ghost, 2.0);
            Set(PokeType.Dark, PokeType.Dark, 0.5);
            Set(PokeType.Dark, PokeType.Fairy, 0.5);

            Set(PokeType.Steel, PokeType.Fire, 0.5);
            Set(PokeType.Steel, PokeType.Water, 0.5);
            Set(PokeType.Steel, PokeType.Electric, 0.5);
            Set(PokeType.Steel, PokeType.Ice, 2.0);
            Set(PokeType.Steel, PokeType.Rock, 2.0);
            Set(PokeType.Steel, PokeType.Steel, 0.5);
            Set(PokeType.Steel, PokeType.Fairy, 2.0);

            Set(PokeType.Fairy, PokeType.Fire, 0.5);
            Set(PokeType.Fairy, PokeType.Fighting, 2.0);
            Set(PokeType.Fairy, PokeType.Poison, 0.5);
            Set(PokeType.Fairy, PokeType.Dragon, 2.0);
            Set(PokeType.Fairy, PokeType.Dark, 2.0);
            Set(PokeType.Fairy, PokeType.Steel, 0.5);

        }
        private static void Set(PokeType atk, PokeType def, double multiplier) => Chart[(int)atk, (int)def] = multiplier;
        public static double Effectiveness(PokeType attackType, ReadOnlySpan<PokeType> defendTypes)
        {
            double m = 1.0;
            for (int i = 0; i < defendTypes.Length; i++)
                m *= Chart[(int)attackType, (int)defendTypes[i]];
            return m;
        }
    }
}
