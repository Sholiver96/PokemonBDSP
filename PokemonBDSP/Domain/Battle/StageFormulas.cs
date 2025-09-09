using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle
{
    public static class StageFormulas
    {
        // Stat and speed stages
        public static double StageMultiplier(int stage)
        {
            stage = Math.Clamp(stage, -6, 6);
            if (stage >= 0) return (2.0 + stage) / 2.0; // 0=>1.0, +1=>1.5, +2=>2.0, ...
            int a = 2, b = 2 + Math.Abs(stage);         // -1 => 2/3 ≈ 0.6667
            return (double)a / b;
        }
        // Accuracy/Evasion stages act as hit chance modifiers
        // multiplier = (3+n)/3 for positive; 3/(3+|n|) for negative
        public static double AccEvaMultiplier(int stage)
        {
            stage = Math.Clamp(stage, -6, 6);
            if (stage >= 0) return (3.0 + stage) / 3.0;  // +1 => 4/3
            int a = 3, b = 3 + Math.Abs(stage);          // -1 => 3/4
            return (double)a / b;
        }
    }
}
