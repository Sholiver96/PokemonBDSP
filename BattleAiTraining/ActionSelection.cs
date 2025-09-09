using PokemonBDSP.Domain.Battle.RNG;
using TorchSharp;
using static TorchSharp.torch;

namespace BattleAiTraining
{
    public static class ActionSelection
    {
        // logits: [batch, 4]
        // mask:   length-4 bool[] where true = valid
        public static (int action, Tensor maskedLogits, Tensor probs) MaskedCategorical(Tensor logits, bool[] mask, IRng rng)
        {
            if (logits.shape.Length != 2 || logits.shape[1] != 4)
                throw new ArgumentException("Expected logits with shape [1,4]");
            using var negInf = torch.tensor(float.NegativeInfinity);
            // Build mask tensor: valid -> 0 add, invalid -> -Inf
            var add = torch.zeros_like(logits);
            for (int i = 0; i < 4; i++)
            {
                if (!mask[i])
                    add[0, i] = negInf;
            }
            var maskedLogits = logits + add;
            var probs = maskedLogits.softmax(1);
            // Sample or argmax
            // For exploration, you can sample; for now, pick argmax with random tie-breaker.
            var probsData = probs.data<float>().ToArray();
            int argMax = ArgMaxMasked(probsData, mask, rng);
            return (argMax, maskedLogits, probs);
        }
        private static int ArgMaxMasked(float[] probs, bool[] mask, IRng rng)
        {
            float best = float.NegativeInfinity;
            var bestIdx = new List<int>(4);
            for (int i = 0; i < 4; i++)
            {
                if (!mask[i]) continue;
                if (probs[i] > best)
                {
                    best = probs[i];
                    bestIdx.Clear();
                    bestIdx.Add(i);
                }
                else if (Math.Abs(probs[i] - best) < 1e-6)
                {
                    bestIdx.Add(i);
                }
            }
            if (bestIdx.Count == 0) return 0; // fallback
            int pick = rng.NextInt(0, bestIdx.Count);
            return bestIdx[pick];
        }
    }
}
