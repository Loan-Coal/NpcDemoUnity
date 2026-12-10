using System.IO;
using NpcDemo.EngineApi;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Test seam of the playable scene: when set, E-interaction talks through this transport
    /// instead of the real engine client. Read at interaction time, not at scene load.</summary>
    public static class PlayableSceneWiring
    {
        static RestTransport? _override;

        /// <summary>Clearing the override ends a test session: the loaded scene's player is removed so that
        /// it cannot steer the head look-at of bodies in later tests.</summary>
        public static RestTransport? TransportOverride
        {
            get => _override;
            set
            {
                if (value == null && _override != null) RemovePlayers();
                _override = value;
            }
        }

        static void RemovePlayers()
        {
            foreach (var player in GameObject.FindGameObjectsWithTag("Player")) Object.Destroy(player);
        }

        internal static EngineConfig LoadConfig()
        {
            var root = Directory.GetParent(Application.dataPath)!.FullName;
            return File.Exists(Path.Combine(root, "Config", "engine.local.json"))
                ? EngineConfig.Load(root)
                : new EngineConfig();
        }

        internal static RestTransport CreateTransport(EngineConfig config) =>
            _override ?? new RestTransport(config, new SystemHttpSender());
    }
}
