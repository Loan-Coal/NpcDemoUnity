using NpcDemo.EngineApi;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Lives on the player: on E near an NPC, opens the dialogue panel for the nearest NpcMarker.</summary>
    [RequireComponent(typeof(Interactor))]
    public sealed class InteractionDialogue : MonoBehaviour
    {
        [SerializeField] DialoguePanel _panel = null!;

        Interactor _interactor = null!;

        public DialoguePanel Panel
        {
            get => _panel;
            set => _panel = value;
        }

        /// <summary>The NPC the open dialogue belongs to; null before the first dialogue.</summary>
        public NpcMarker? CurrentNpc { get; private set; }

        void Awake() => _interactor = GetComponent<Interactor>();
        void OnEnable() => _interactor.InteractRequested += OnInteract;
        void OnDisable() => _interactor.InteractRequested -= OnInteract;

        void OnInteract()
        {
            var marker = Nearest();
            if (marker == null || _panel == null) return;
            var config = PlayableSceneWiring.LoadConfig();
            var transport = PlayableSceneWiring.CreateTransport(config);
            var fallback = FallbackLines.Load(FallbackLines.DataPath);
            CurrentNpc = marker;
            _panel.Open(new DialogueSession(marker.NpcId, transport, fallback, config.PlayerId));
        }

        NpcMarker? Nearest()
        {
            NpcMarker? best = null;
            float bestSqr = float.MaxValue;
            foreach (var m in FindObjectsByType<NpcMarker>(FindObjectsSortMode.None))
            {
                float d = (m.transform.position - transform.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = m; }
            }
            return best;
        }
    }
}
