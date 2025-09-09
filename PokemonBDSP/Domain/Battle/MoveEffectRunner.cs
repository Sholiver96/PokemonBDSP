using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PokemonBDSP.Domain.Battle
{
    public static class MoveEffectRunner
    {
        // EffectId conventions from your JSON:
        // - "lower_stat" with EffectParams: { "TargetStat": "Defense", "Stages": "-1", "Chance":"1.0", "Target":"Target|Self|AllAdjacentFoes" }
        // - "raise_stat" with EffectParams: { ... }
        // Optional Chance in [0,1]. If missing => 1.0
        public static void ApplyOnHitSecondary(BattleContext ctx, Side userSide, BattlePokemon user, BattlePokemon target, Move move)
        {
            if (string.IsNullOrWhiteSpace(move.EffectId)) return;
            switch (move.EffectId)
            {
                case "lower_stat":
                case "raise_stat":
                    ApplyStageChange(ctx, userSide, user, target, move);
                    break;
                default:
                    // Other effects later (flinch, burn, etc.)
                    break;
            }
        }
        private static void ApplyStageChange(BattleContext ctx, Side userSide, BattlePokemon user, BattlePokemon target, Move move)
        {
            var p = move.EffectParams ?? new Dictionary<string, string>();
            var statName = p.TryGetValue("TargetStat", out var s) ? s : null;
            var stageStr = p.TryGetValue("Stages", out var st) ? st : "0";
            var chanceStr = p.TryGetValue("Chance", out var ch) ? ch : "1.0";
            var targetSel = p.TryGetValue("Target", out var tg) ? tg : "Target";
            if (statName is null) return;
            if (!Enum.TryParse<Stat>(statName, ignoreCase: true, out var stat)) return;
            int stages = 0;
            int.TryParse(stageStr, out stages);
            double chance = 1.0;
            double.TryParse(chanceStr, out chance);
            if (ctx.Rng.NextDouble() > chance) return;
            bool isRaise = move.EffectId == "raise_stat";
            int delta = isRaise ? stages : -Math.Abs(stages);
            // Handle Simple and Contrary
            // Simple doubles stage changes
            if (HasAbility(user, "simple")) delta *= 2;
            // Contrary inverts stage changes applied to its holder
            // Only applies if the target of the change has Contrary
            // If user applies to self and user has Contrary, invert
            // If user applies to foe and foe has Contrary, invert
            // Determine recipients per Target param
            var recipients = SelectRecipients(ctx, userSide, user, target, targetSel);
            foreach (var (mon, ownerSide) in recipients)
            {
                double phiBefore = Potential.OffensivePotential(user, target);
                int appliedDelta = delta;
                if (HasAbility(mon, "contrary")) appliedDelta = -appliedDelta;
                int before = mon.Stages.Get(stat);
                int actualApplied = mon.Stages.Add(stat, appliedDelta);
                int after = mon.Stages.Get(stat);
                double phiAfter = Potential.OffensivePotential(user, target);
                if (actualApplied == 0)
                {
                    ctx.Info($"{ownerSide.Name}'s {mon.Species.Name}'s {stat} won’t go any " + (appliedDelta > 0 ? "higher!" : "lower!"));
                }
                else
                {
                    ctx.Info(StageChangeText(ownerSide, mon, stat, actualApplied));
                    // Shaping: small bonus for effective stage changes
                    // Perspective: reward the acting side (userSide)
                    // Heuristic: self-raise and foe-lower are both “good”; magnitude scaled by |delta|/6
                    double mag = Math.Abs(actualApplied) / 6.0;           // 0..1
                    bool actedOnSelf = ReferenceEquals(ownerSide, userSide);
                    double lambda = 1.0;  // start small
                    double gamma = 0.99;
                    double rShape = lambda * (gamma * phiAfter - phiBefore);
                    ctx.AddShaping(userSide, rShape);

                    // Trigger Defiant/Competitive if this was a DEBUFF from an opposing source
                    bool cameFromOpponent = !ReferenceEquals(ownerSide, userSide);
                    if (cameFromOpponent && actualApplied < 0)
                    {
                        TriggerDefiantCompetitive(ctx, mon, ownerSide);
                    }
                }
                // Hooks for Competitive/Defiant (later): if a stat is lowered by opponent, raise SpAtk/Attack 2 stages
                // if (actual < 0 && ownerSide != userSide) TriggerDefiantCompetitive(ctx, mon, ownerSide);
            }
        }
        private static bool HasAbility(BattlePokemon mon, string abilityId)
            => string.Equals(mon.Ability.Id, abilityId, StringComparison.OrdinalIgnoreCase); // adapt to your model
        private static IEnumerable<(BattlePokemon mon, Side owner)> SelectRecipients(BattleContext ctx, Side userSide, BattlePokemon user, BattlePokemon target, string targetSel)
        {
            targetSel = targetSel.ToLowerInvariant();
            if (targetSel == "self") yield return (user, userSide);
            else if (targetSel == "target") yield return (target, ctx.OpponentOf(userSide));
            else if (targetSel == "alladjacentfoes")
            {
                // Singles: only target. Doubles would include both.
                yield return (target, ctx.OpponentOf(userSide));
            }
            else
            {
                // Default to target
                yield return (target, ctx.OpponentOf(userSide));
            }
        }
        private static string StageChangeText(Side owner, BattlePokemon mon, Stat stat, int actualDelta)
        {
            string dir = actualDelta > 0 ? "rose" : "fell";
            int mag = Math.Abs(actualDelta);
            string how = mag switch
            {
                1 => "",
                2 => " sharply",
                3 => " drastically",
                _ => $" {mag} stages"
            };
            return $"{owner.Name}'s {mon.Species.Name}'s {stat} {dir}{how}!";
        }
        private static void TriggerDefiantCompetitive(BattleContext ctx, BattlePokemon mon, Side ownerSide)
        {
            // Defiant: +2 Attack if any stat lowered by an opposing Pokémon
            if (HasAbility(mon, "defiant"))
            {
                int delta = mon.Stages.Add(Stat.Attack, +2);
                if (delta != 0)
                    ctx.Info($"{ownerSide.Name}'s {mon.Species.Name}'s Attack rose sharply!");
            }
            // Competitive: +2 Sp. Atk if any stat lowered by an opposing Pokémon
            if (HasAbility(mon, "competitive"))
            {
                int delta = mon.Stages.Add(Stat.SpAttack, +2);
                if (delta != 0)
                    ctx.Info($"{ownerSide.Name}'s {mon.Species.Name}'s Sp. Atk rose sharply!");
            }
        }
    }
    public static class Potential
    {
        public static double OffensivePotential(BattlePokemon self, BattlePokemon opp)
        {
            // Attack stage normalized (0..1 after rectifier)
            double atkNorm = Math.Max(0.0, self.Stages.Get(Stat.Attack) / 6.0);
            // Estimate best expected damage fraction with current stats
            double bestRate = 0.0;
            foreach (var mv in self.Moves)
            {
                if (mv == null || mv.Power is null) continue;
                // crude expected damage
                double acc = mv.Accuracy.HasValue ? mv.Accuracy.Value / 100.0 : 1.0;
                double eff = TypeChart.Effectiveness(mv.Type, opp.Species.Types);
                double stab = self.HasType(mv.Type) ? 1.5 : 1.0;
                // Simple stage-aware proxy: use stage-adjusted A/D
                int A = (mv.Category == MoveCategory.Physical) ? self.GetBattleAttack() : self.GetBattleSpAttack();
                int D = (mv.Category == MoveCategory.Physical) ? opp.GetBattleDefense() : opp.GetBattleSpDefense();
                // Rough damage proxy (not exact formula): scale by A/D, power, eff, stab
                double ratio = Math.Max(0.1, A / Math.Max(1.0, (double)D));
                double dmg = ratio * mv.Power.Value * eff * stab;
                double expDmg = acc * dmg;
                double rate = expDmg / Math.Max(1.0, opp.MaxHP);
                if (rate > bestRate) bestRate = rate;
            }
            // Weighted potential
            return 0.2 * atkNorm + 0.8 * Math.Min(1.0, bestRate);
        }
    }
}
