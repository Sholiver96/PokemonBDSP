using PokemonBDSP.Domain.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace PokemonBDSP.Infrastructure.Dex
{
    public sealed class JsonDexRepository : IPokedexRepository
    {
        public IReadOnlyDictionary<string, Species> Species { get; }
        public IReadOnlyDictionary<string, Move> Moves { get; }
        public IReadOnlyDictionary<string, Nature> Natures { get; }
        public IReadOnlyDictionary<string, Ability> Abilities { get; }
        public IReadOnlyDictionary<string, Item> Items { get; }

        private JsonDexRepository(
        Dictionary<string, Species> species,
        Dictionary<string, Move> moves,
        Dictionary<string, Nature> natures,
        Dictionary<string, Ability> abilities,
        Dictionary<string, Item> items)
        {
            Species = species;
            Moves = moves;
            Natures = natures;
            Abilities = abilities;
            Items = items;
        }

        public static JsonDexRepository LoadFromFolder(string folder)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };
            options.Converters.Add(new JsonStringEnumConverter());

            static List<T> LoadList<T>(string path, JsonSerializerOptions options)
            {
                return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), options) ?? throw new InvalidOperationException($"Failed to load {path}");
            }
            var species = LoadList<Species>(Path.Combine(folder, "species.json"), options);
            var moves = LoadList<Move>(Path.Combine(folder, "moves.json"), options);
            var natures = LoadList<Nature>(Path.Combine(folder, "natures.json"), options);
            var abilities = LoadList<Ability>(Path.Combine(folder, "abilities.json"), options);
            var items = LoadList<Item>(Path.Combine(folder, "items.json"), options);

            var repo = new JsonDexRepository(
                species.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase),
                moves.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase),
                natures.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase),
                abilities.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase),
                items.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase));

            DexValidator.Validate(repo);
            return repo;
        }
    }
}
