using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleAiTraining
{
    /// <summary>
    /// Centralized reward and shaping policy for RL training.
    /// Use one instance per learning agent (per perspective).
    /// </summary>
    public sealed class RewardTracker
    {
        // Configurable constants (tune here)
        public double TimePenaltyPerTurn { get; set; } = 0.02;     // subtract each turn to encourage faster KOs
        public double WinBonus { get; set; } = 2.0;       // terminal win bonus
        public double LossPartialFactor { get; set; } = 0.4;       // partial credit on loss if you dealt damage
        public double SurvivalFactor { get; set; } = 0.2;       // bonus for remaining HP when you win
        public bool SurvivalOnWinOnly { get; set; } = true;      // survival bonus only when winning
        // Shaping knobs
        public double StageChangeBaseBonus { get; set; } = 0.02; // per applied stage magnitude/6
        public double PotentialLambda { get; set; } = 0.20; // scaling for potential shaping
        public double PotentialGamma { get; set; } = 0.99; // potential-based shaping discount
        public double OffensiveAtkWeight { get; set; } = 0.20; // Φ weight on attack stage
        public double OffensiveDamageWeight { get; set; } = 0.80; // Φ weight on best expected damage rate
        // Internal rolling HPs for per-turn reward from this agent's perspective
        private int _prevSelfHP;
        private int _prevOppHP;
        // Per-turn shaping accumulator for this agent
        private double _shaping;
        public RewardTracker(int initialSelfHP, int initialOppHP)
        {
            _prevSelfHP = initialSelfHP;
            _prevOppHP = initialOppHP;
        }
        public void ResetHP(int selfHP, int oppHP)
        {
            _prevSelfHP = selfHP;
            _prevOppHP = oppHP;
        }
        /// <summary>
        /// Per-turn base reward from this agent's perspective: damage dealt minus damage taken,
        /// plus a small time penalty to prefer faster wins.
        /// </summary>
        public double PerTurnReward(int curSelfHP, int maxSelfHP, int curOppHP, int maxOppHP)
        {
            int selfLoss = Math.Max(0, _prevSelfHP - curSelfHP);
            int oppLoss = Math.Max(0, _prevOppHP - curOppHP);
            _prevSelfHP = curSelfHP;
            _prevOppHP = curOppHP;
            double selfFrac = maxSelfHP > 0 ? (double)selfLoss / maxSelfHP : 0.0;
            double oppFrac = maxOppHP > 0 ? (double)oppLoss / maxOppHP : 0.0;
            double r = (oppFrac - selfFrac) - TimePenaltyPerTurn;
            return r;
        }
        /// <summary>
        /// Episode end bonus.
        /// </summary>
        public static double TerminalReward(
            bool youWon,
            int finalSelfHP, int maxSelfHP,
            int finalOppHP, int maxOppHP,
            double winBonus = 2.0,
            double lossPartialFactor = 0.4,
            double survivalFactor = 0.2,
            bool includeSurvivalOnWinOnly = true)
        {
            if (youWon)
            {
                double surv = maxSelfHP > 0 ? (double)finalSelfHP / maxSelfHP : 0.0;
                double bonus = winBonus + (includeSurvivalOnWinOnly ? (survivalFactor * surv) : 0.0);
                return bonus;
            }
            else
            {
                double dealt = maxOppHP > 0 ? 1.0 - (double)finalOppHP / maxOppHP : 0.0;
                return lossPartialFactor * dealt;
            }
        }
        /// <summary>
        /// Add shaping for a successful stat stage change that actually applied (not clamped or inverted away).
        /// Magnitude is scaled by |delta|/6 and StageChangeBaseBonus.
        /// Call this for the acting agent when the change benefits them (self-raise or opponent-lower).
        /// </summary>
        public void AddStageChangeShaping(int actualAppliedStages)
        {
            if (actualAppliedStages == 0) return;
            double mag = Math.Min(1.0, Math.Abs(actualAppliedStages) / 6.0);
            _shaping += StageChangeBaseBonus * mag;
        }
        /// <summary>
        /// Potential-based shaping: add λ * (γ * Φ(s') − Φ(s)) for this agent.
        /// Φ encourages attack stage and higher expected damage rate.
        /// </summary>
        public void AddPotentialShaping(
            double phiBefore, double phiAfter)
        {
            double rShape = PotentialLambda * (PotentialGamma * phiAfter - phiBefore);
            _shaping += rShape;
        }
        /// <summary>
        /// Compute offensive potential Φ for this agent in the current state.
        /// </summary>
        public double OffensivePotential(BattlePokemon self, BattlePokemon opp)
        {
            // Attack stage normalized [0..1] (rectified)
            double atkNorm = Math.Max(0.0, self.Stages.Get(Stat.Attack) / 6.0);
            // Best expected damage fraction over current moves
            double bestRate = 0.0;
            foreach (var mv in self.Moves)
            {
                if (mv == null || mv.Power is null) continue;
                double acc = mv.Accuracy.HasValue ? mv.Accuracy.Value / 100.0 : 1.0;
                double eff = TypeChart.Effectiveness(mv.Type, opp.Species.Types);
                double stab = self.HasType(mv.Type) ? 1.5 : 1.0;
                int A = (mv.Category == MoveCategory.Physical) ? self.GetBattleAttack() : self.GetBattleSpAttack();
                int D = (mv.Category == MoveCategory.Physical) ? opp.GetBattleDefense() : opp.GetBattleSpDefense();
                double ratio = Math.Max(0.1, A / Math.Max(1.0, (double)D));
                double dmg = ratio * mv.Power.Value * eff * stab; // rough proxy
                double expD = acc * dmg;
                double rate = expD / Math.Max(1.0, opp.MaxHP);
                if (rate > bestRate) bestRate = rate;
            }
            double phi = OffensiveAtkWeight * atkNorm + OffensiveDamageWeight * Math.Min(1.0, bestRate);
            return phi;
        }
        /// <summary>
        /// Consume shaping accumulated this turn for this agent and reset it.
        /// </summary>
        public double ConsumeShaping()
        {
            var s = _shaping;
            _shaping = 0.0;
            return s;
        }
    }
}
