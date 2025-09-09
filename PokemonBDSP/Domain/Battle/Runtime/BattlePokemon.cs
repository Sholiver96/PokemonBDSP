using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle.Runtime
{
    public class BattlePokemon
    {
        public Species Species { get; }
        public int Level { get; }
        public StatBlock IVs { get; }
        public StatBlock EVs { get; }
        public Nature Nature { get; }
        public Ability Ability { get; }
        public Item? Item { get; }
        public Move[] Moves { get; }

        public StageState Stages { get; } = new();

        public int MaxHP { get; }
        public int Attack { get; }
        public int Defense { get; }
        public int SpAttack { get; }
        public int SpDefense { get; }
        public int Speed { get; }

        public int CurrentHP { get; set; }
        private int[] _pp = new int[4];

        public int GetBattleAttack() => ApplyStage(Attack, Stages.Get(Stat.Attack));
        public int GetBattleDefense() => ApplyStage(Attack, Stages.Get(Stat.Defense));
        public int GetBattleSpAttack() => ApplyStage(Attack, Stages.Get(Stat.SpAttack));
        public int GetBattleSpDefense() => ApplyStage(Attack, Stages.Get(Stat.SpDefense));
        public int GetBattleSpeed() => ApplyStage(Attack, Stages.Get(Stat.Speed));

        public BattlePokemon(
            Species species,
            TrainerPokemon build,
            Nature nature,
            Ability ability,
            Item? item,
            Move[] moves)
        {
            Species = species;
            Level = build.Level;
            IVs = build.IVs;
            EVs = build.EVs;
            Nature = nature;
            Ability = ability;
            Item = item;
            Moves = moves;

            MaxHP = ComputeHP(species.BaseStats.HP, IVs.HP, EVs.HP, Level);
            Attack = ComputeStat(species.BaseStats.Attack, IVs.Attack, EVs.Attack, Level, NatureLookup.GetModifier(nature, Stat.Attack));
            Defense = ComputeStat(species.BaseStats.Defense, IVs.Defense, EVs.Defense, Level, NatureLookup.GetModifier(nature, Stat.Defense));
            SpAttack = ComputeStat(species.BaseStats.SpAttack, IVs.SpAttack, EVs.SpAttack, Level, NatureLookup.GetModifier(nature, Stat.SpAttack));
            SpDefense = ComputeStat(species.BaseStats.SpDefense, IVs.SpDefense, EVs.SpDefense, Level, NatureLookup.GetModifier(nature, Stat.SpDefense));
            Speed = ComputeStat(species.BaseStats.Speed, IVs.Speed, EVs.Speed, Level, NatureLookup.GetModifier(nature, Stat.Speed));

            CurrentHP = MaxHP;
            InitializePP();
        }

        public bool HasType(PokeType type) => Species.Types.Contains(type);
        public int GetPP(int slot) => _pp[slot];
        public void SetPP(int slot, int value) => _pp[slot] = value;

        private static int ComputeHP(int baseStat, int iv, int ev, int level)
        {
            return level + 10 + (2 * baseStat + iv + ev / 4) * level / 100;
        }

        private static int ComputeStat(int baseStat, int iv, int ev, int level, double natureMod)
        {
            return (int)(natureMod * ((2 * baseStat + iv + ev / 4) * level) / 100);
        }

        private void InitializePP()
        {
            for (int i = 0; i < Moves.Length; i++)
            {
                if (Moves[i] is null) { _pp[i] = 0; continue; }
                _pp[i] = Moves[i].PP;
            }
        }
        private static int ApplyStage(int baseStat, int stage)
        {
            // Standard stage multipliers:
            // n >= 0: (2+n)/2 ; n < 0: 2/(2+|n|)
            // For accuracy/evasion we’ll use a separate function.
            double mult = StageFormulas.StageMultiplier(stage);
            // Optionally floor after applying; core games do integer arithmetic later in the formula.
            return Math.Max(1, (int)Math.Floor(baseStat * mult));
        }
    }
}
