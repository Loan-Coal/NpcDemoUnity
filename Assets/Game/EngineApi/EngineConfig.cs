using System.IO;
using Newtonsoft.Json;

namespace NpcDemo.EngineApi
{
    /// <summary>Runtime configuration for the NPC Engine client, loaded from Config/engine.local.json.</summary>
    public sealed class EngineConfig
    {
        [JsonProperty("baseUrl")]
        public string BaseUrl { get; set; } = "http://127.0.0.1:8000";

        [JsonProperty("apiKey")]
        public string ApiKey { get; set; } = string.Empty;

        [JsonProperty("playerId")]
        public string PlayerId { get; set; } = "player_demo";

        [JsonProperty("dialogueTimeoutSeconds")]
        public int DialogueTimeoutSeconds { get; set; } = 30;

        [JsonProperty("healthTimeoutSeconds")]
        public int HealthTimeoutSeconds { get; set; } = 3;

        [JsonProperty("clockTimeoutSeconds")]
        public int ClockTimeoutSeconds { get; set; } = 10;

        /// <summary>Loads engine.local.json from projectRoot/Config/. Throws if the file is absent.</summary>
        public static EngineConfig Load(string projectRoot)
        {
            var path = Path.Combine(projectRoot, "Config", "engine.local.json");
            var json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<EngineConfig>(json)!;
        }
    }
}
