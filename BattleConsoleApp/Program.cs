using PokemonBDSP.Domain.Battle;
using PokemonBDSP.Domain.Battle.Controllers;
using PokemonBDSP.Domain.Battle.RNG;
using PokemonBDSP.Domain.Battle.Runtime;
using PokemonBDSP.Domain.ValueObjects;
using PokemonBDSP.Infrastructure.Dex;

namespace BattleConsoleApp
{
    internal class Program
    {
        public static async Task Main()
        {
            // Load your repo and build two Pokémon
            var dex = JsonDexRepository.LoadFromFolder("Data");
            var factory = new BattleFactory(dex);
            var aBuild = new TrainerPokemon(
                SpeciesId: "turtwig",
                Level: 10,
                IVs: new StatBlock(31, 31, 31, 31, 31, 31),
                EVs: new StatBlock(0, 0, 0, 0, 0, 0),
                NatureId: "adamant",
                AbilityId: "overgrow",
                ItemId: null,
                MoveIds: new[] { "tackle", "razor-leaf", "growl", "leer" }
            );
            var bBuild = new TrainerPokemon(
                SpeciesId: "piplup",
                Level: 10,
                IVs: new StatBlock(31, 31, 31, 31, 31, 31),
                EVs: new StatBlock(0, 0, 0, 0, 0, 0),
                NatureId: "hardy",
                AbilityId: "keen-eye",
                ItemId: null,
                MoveIds: new[] { "pound", "water-gun", "growl", "leer" }
            );
            var aMon = factory.Create(aBuild);
            var bMon = factory.Create(bBuild);
            var sideA = new Side("Player A", aMon, new ConsoleController());
            var sideB = new Side("Player B", bMon, new ConsoleController());
            var ctx = new BattleContext(sideA, sideB, new DeterministicRng(seed: 42));
            var engine = new TurnEngine();
            Console.WriteLine("Battle start!");
            while (true)
            {
                bool over = await engine.ExecuteTurnAsync(ctx);
                ctx.Log.PrintAndClear();
                if (over) break;
            }
            Console.WriteLine("Battle ended.");
        }
    }
}
