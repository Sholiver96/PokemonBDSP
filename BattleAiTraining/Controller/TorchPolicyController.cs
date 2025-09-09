using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TorchSharp.Modules;
using static TorchSharp.torch;

namespace BattleAiTraining.Controller
{
    public sealed class TorchPolicyController : IController
    {
        private readonly Sequential _net;
        private readonly Device _device;
        private readonly double _epsilon;
        private readonly Random _rng;

        public TorchPolicyController(Sequential net, Device device, double epsilon = 0.05, int? seed = null)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _epsilon = Math.Clamp(epsilon, 0.0, 1.0);
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            var opp = ctx.OpponentOf(side).Active;

            var (state, maskAdd) = FeatureEncoder.EncodeState(self, opp, _device);

            var logits = _net.forward(state);

            var maskedLogits = logits + maskAdd;

            int action = ChooseAction(maskedLogits, maskAdd);

            var mv = self.Moves[action];
            ctx.Info($"{side.Name} (NN) selects: {mv.Name}");

            return Task.FromResult(new ActionChoice(action, 0));
        }

        private int ChooseAction(Tensor maskedLogits, Tensor maskAdd)
        {
            var maskArray = maskAdd.data<float>().ToArray();
            bool[] valid = new bool[4];
            int validCount = 0;
            for(int i = 0; i < 4; i++)
            {
                valid[i] = maskArray[i] == 0f;
                if (valid[i]) validCount++;
            }

            if(validCount > 0 && _rng.NextDouble() < _epsilon)
            {
                int k = _rng.Next(validCount);
                for(int i = 0; i < 4; i++)
                {
                    if (!valid[i]) continue;
                    if (k-- == 0) return i;
                }
            }

            var probs = maskedLogits.softmax(1);
            var p = probs.data<float>().ToArray();

            float best = float.NegativeInfinity;
            int bestIdx = 0;
            for(int i = 0; i < 4; i++)
            {
                if (!valid[i]) continue;
                if (p[i] > best)
                {
                    best = p[i];
                    bestIdx = i;
                }
            }
            return bestIdx;
        }
    }
}
