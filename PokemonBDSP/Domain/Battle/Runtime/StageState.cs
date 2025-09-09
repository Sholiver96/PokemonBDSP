using PokemonBDSP.Domain.ValueObjects;

namespace PokemonBDSP.Domain.Battle.Runtime
{
    public sealed class StageState
    {
        // Backing fields (not auto-properties) to keep it simple
        private int _attack;
        private int _defense;
        private int _spAttack;
        private int _spDefense;
        private int _speed;
        private int _accuracy;
        private int _evasion;
        public void Reset()
        {
            _attack = _defense = _spAttack = _spDefense = _speed = _accuracy = _evasion = 0;
        }
        public int Get(Stat stat)
        {
            return stat switch
            {
                Stat.Attack => _attack,
                Stat.Defense => _defense,
                Stat.SpAttack => _spAttack,
                Stat.SpDefense => _spDefense,
                Stat.Speed => _speed,
                Stat.Accuracy => _accuracy,
                Stat.Evasion => _evasion,
                _ => 0
            };
        }
        // Add a delta to the stage, clamp to [-6, +6], return the actual applied delta
        public int Add(Stat stat, int delta)
        {
            int before = Get(stat);
            int after = Clamp(before + delta);
            switch (stat)
            {
                case Stat.Attack: _attack = after; break;
                case Stat.Defense: _defense = after; break;
                case Stat.SpAttack: _spAttack = after; break;
                case Stat.SpDefense: _spDefense = after; break;
                case Stat.Speed: _speed = after; break;
                case Stat.Accuracy: _accuracy = after; break;
                case Stat.Evasion: _evasion = after; break;
                default: /* ignore unsupported */ break;
            }
            return after - before;
        }
        private static int Clamp(int v) => v < -6 ? -6 : (v > 6 ? 6 : v);
    }
}
