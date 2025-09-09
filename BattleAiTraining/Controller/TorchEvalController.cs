using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;
using TorchSharp.Modules;
using static TorchSharp.torch;

namespace BattleAiTraining.Controller
{
    public sealed class TorchEvalController : IController
    {
        private readonly Sequential _net;
        private readonly Device _device;
        private readonly object _forwardLock = new();
        public TorchEvalController(Sequential net, Device device)
        {
            _net = net ?? throw new ArgumentNullException(nameof(net));
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }
        public Task<ActionChoice> ChooseActionAsync(BattleContext ctx, Side side, CancellationToken ct = default)
        {
            var self = side.Active;
            var opp = ctx.OpponentOf(side).Active;
            var (state, maskAdd) = FeatureEncoder.EncodeState(self, opp, _device);
            Tensor logits;
            Tensor masked;
            Tensor probs;
            lock (_forwardLock)
            {
                logits = _net.forward(state);
                masked = logits + maskAdd;
                probs = masked.softmax(1);
            }
            var p = probs.data<float>().ToArray();
            var mask = maskAdd.data<float>().ToArray();
            int bestIdx = 0;
            float bestProb = float.NegativeInfinity;
            for (int i = 0; i < 4; i++)
            {
                bool valid = mask[i] == 0f;
                if (!valid) continue;
                if (p[i] > bestProb) { bestProb = p[i]; bestIdx = i; }
            }
            ctx.Info($"{side.Name} (EvalNN) selects: {self.Moves[bestIdx].Name}");
            return Task.FromResult(new ActionChoice(bestIdx, 0));
        }
    }
}
