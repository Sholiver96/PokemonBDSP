
using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.Data;
using PokemonBDSP.Domain.ValueObjects;
using TorchSharp;
using static TorchSharp.torch;

namespace BattleAiTraining
{
    using System;
    using TorchSharp;
    using static TorchSharp.torch;

    public static class FeatureEncoder
    {
        public const int InputDim = 100;

        // Encodes the current decision state from "self" perspective.
        // Returns:
        //  - state: [1, 42] float tensor on "device"
        //  - maskAdd: [1, 4] float tensor on "device" (0 for valid, -1e9 for invalid)
        public static (Tensor state, Tensor maskAdd) EncodeState(
            BattlePokemon self,
            BattlePokemon opp,
            Device device)
        {
            // Global features
            float selfHpFrac = (float)self.CurrentHP / Math.Max(1, self.MaxHP);
            float oppHpFrac = (float)opp.CurrentHP / Math.Max(1, opp.MaxHP); 
            float selfFaster = self.GetBattleSpeed() >= opp.GetBattleSpeed() ? 1f : 0f;

            //type coverage
            float stabCoverageMax = 0f, bestEff = 0f, avgEff = 0f;

            //stage globals [-1,1]
            float S(int v) => Math.Clamp(v / 6f, -1f, 1f);
            var selfStages = new float[]
            {
                S(self.Stages.Get(Stat.Attack)),
                S(self.Stages.Get(Stat.Defense)),
                S(self.Stages.Get(Stat.SpAttack)),
                S(self.Stages.Get(Stat.SpDefense)),
                S(self.Stages.Get(Stat.Speed)),
                S(self.Stages.Get(Stat.Accuracy)),
                S(self.Stages.Get(Stat.Evasion))
            };
            var oppStages = new float[]
            {
                S(opp.Stages.Get(Stat.Attack)),
                S(opp.Stages.Get(Stat.Defense)),
                S(opp.Stages.Get(Stat.SpAttack)),
                S(opp.Stages.Get(Stat.SpDefense)),
                S(opp.Stages.Get(Stat.Speed)),
                S(opp.Stages.Get(Stat.Accuracy)),
                S(opp.Stages.Get(Stat.Evasion))
            };

            var feats = new float[InputDim];
            bool[] valid = new bool[4];

            int idx = 0;
            feats[idx++] = selfHpFrac;
            feats[idx++] = oppHpFrac;
            feats[idx++] = selfFaster;
            var effPerMove = new float[4];
            for (int i = 0; i < 4; i++)
            {
                var mv = (self.Moves.Length > i) ? self.Moves[i] : null;
                if (mv == null) continue;
                double eff = TypeChart.Effectiveness(mv.Type, opp.Species.Types);
                float effNorm = EffectivenessToUnit(eff);
                effPerMove[i] = effNorm;
                if (self.HasType(mv.Type)) stabCoverageMax = Math.Max(stabCoverageMax, effNorm);
                bestEff = Math.Max(bestEff, effNorm);
                avgEff += effNorm;
            }
            avgEff /= 4f;
            feats[idx++] = stabCoverageMax;
            feats[idx++] = bestEff;
            feats[idx++] = avgEff;
            for (int i = 0; i < 7; i++) feats[idx++] = selfStages[i];
            for (int i = 0; i < 7; i++) feats[idx++] = oppStages[i];

            // Per-move 20 dims × 4 = 80
            for (int i = 0; i < 4; i++)
            {
                var mv = (self.Moves.Length > i) ? self.Moves[i] : null;
                int pp = self.GetPP(i);
                valid[i] = mv != null && pp > 0;
                // Existing 9
                float ppFrac = (mv != null && mv.PP > 0) ? Math.Clamp(pp / (float)mv.PP, 0f, 1f) : 0f;
                float powerNorm = (mv?.Power is int p) ? Math.Clamp(p / 150f, 0f, 1f) : 0f;
                float accNorm = (mv?.Accuracy is int a) ? Math.Clamp(a / 100f, 0f, 1f) : 1f; // null=>always hits
                float catPhys = mv?.Category == MoveCategory.Physical ? 1f : 0f;
                float catSpec = mv?.Category == MoveCategory.Special ? 1f : 0f;
                float catStatus = mv?.Category == MoveCategory.Status ? 1f : 0f;
                float stab = (mv != null && self.HasType(mv.Type)) ? 1f : 0f;
                float effNorm = effPerMove[i];
                float prioNorm = PriorityToUnit(mv?.Priority ?? 0);
                feats[idx++] = ppFrac;
                feats[idx++] = powerNorm;
                feats[idx++] = accNorm;
                feats[idx++] = catPhys;
                feats[idx++] = catSpec;
                feats[idx++] = catStatus;
                feats[idx++] = stab;
                feats[idx++] = effNorm;
                feats[idx++] = prioNorm;
                // New 11: stage-effect metadata
                float isStage = 0f, targetSelf = 0f, deltaNorm = 0f, chance = 0f;
                var statHot = new float[7]; // A,D,SpA,SpD,Spe,Acc,Eva
                if (mv != null && !string.IsNullOrWhiteSpace(mv.EffectId) &&
                    (mv.EffectId == "raise_stat" || mv.EffectId == "lower_stat"))
                {
                    isStage = 1f;
                    var pms = mv.EffectParams ?? new System.Collections.Generic.Dictionary<string, string>();
                    string statStr = pms.TryGetValue("TargetStat", out var s) ? s : "";
                    string targStr = pms.TryGetValue("Target", out var tg) ? tg : "Target";
                    string stStr = pms.TryGetValue("Stages", out var st) ? st : "0";
                    string chStr = pms.TryGetValue("Chance", out var ch) ? ch : "1.0";
                    if (Enum.TryParse<Stat>(statStr, true, out var statIdx))
                    {
                        int k = StatIndex(statIdx); if (k >= 0) statHot[k] = 1f;
                    }
                    targetSelf = targStr.Equals("Self", StringComparison.OrdinalIgnoreCase) ? 1f : 0f;
                    if (int.TryParse(stStr, out int rawStages))
                    {
                        int signed = (mv.EffectId == "raise_stat") ? Math.Abs(rawStages) : -Math.Abs(rawStages);
                        deltaNorm = Math.Clamp(signed / 6f, -1f, 1f);
                    }
                    if (double.TryParse(chStr, out double chDouble)) chance = (float)Math.Clamp(chDouble, 0.0, 1.0);
                }
                feats[idx++] = isStage;
                feats[idx++] = targetSelf;
                for (int k = 0; k < 7; k++) feats[idx++] = statHot[k];
                feats[idx++] = deltaNorm;
                feats[idx++] = chance;
            }
            // Create tensors on the requested device

            var state = torch.tensor(feats, dtype: ScalarType.Float32, device: device).reshape(1, InputDim);
            // Mask add (0 valid, -1e9 invalid)
            var maskAdd = torch.zeros(new long[] { 1, 4 }, dtype: ScalarType.Float32, device: device);
            for (int i = 0; i < 4; i++) if (!valid[i]) maskAdd[0, i] = -1e9f;
            return (state, maskAdd);
        }

        private static float EffectivenessToUnit(double eff)
        {
            if (eff <= 0.0) return 0f;
            double val = (Math.Log(eff, 2) + 2.0) / 4.0; // 0=>0, 0.5=>0.25, 1=>0.5, 2=>0.75, 4=>1
            return (float)Math.Clamp(val, 0.0, 1.0);
        }
        private static float PriorityToUnit(int prio)
            => Math.Clamp((prio + 1) / 3f, 0f, 1f);
        // Map Stat to 0..6 index in the per-move stat one-hot
        private static int StatIndex(Stat s) => s switch
        {
            Stat.Attack => 0,
            Stat.Defense => 1,
            Stat.SpAttack => 2,
            Stat.SpDefense => 3,
            Stat.Speed => 4,
            Stat.Accuracy => 5,
            Stat.Evasion => 6,
            _ => -1
        };
    }
}
