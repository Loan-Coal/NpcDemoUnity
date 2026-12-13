using System;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.EngineApi.Generated.Model;
using NpcDemo.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace NpcDemo.Presentation.UI
{
    /// <summary>Screen for the dialogue panel (G7.10): shows the NPC name, reply, emotion and relationship,
    /// and takes the player's typed message. Thin: all state lives in <see cref="DialoguePanel"/>.</summary>
    [RequireComponent(typeof(UIDocument), typeof(EmotionBadge), typeof(RelationshipMeter))]
    public sealed class DialogueBox : MonoBehaviour
    {
        public const string RootName = "dialogue-box";
        public const string NpcNameName = "dialogue-npc-name";
        public const string ReplyName = "dialogue-reply";
        public const string InputName = "dialogue-input";
        public const string SendName = "dialogue-send";
        public const string ErrorName = "dialogue-error";
        public const string BadgeName = "dialogue-memories";
        public const string EmotionName = "dialogue-emotion";
        public const string StandingName = "dialogue-standing";
        public const string TrustName = "dialogue-trust";
        public const string FearName = "dialogue-fear";
        public const string AffectionName = "dialogue-affection";

        /// <summary>The text shown in the reply label while the NPC is thinking.</summary>
        public const string ThinkingText = "…";

        const string Dash = "–";
        const string SendText = "Send";
        const string MemoriesText = "Remembers";
        const int PanelSortingOrder = 100;

        [SerializeField] DialoguePanel _panel = null!;

        UIDocument _document = null!;
        PanelSettings? _panelSettings;
        EmotionBadge _emotion = null!;
        RelationshipMeter _relationship = null!;
        VisualElement? _box;
        Label _name = null!, _reply = null!, _error = null!, _memories = null!;
        Label _emotionLabel = null!, _standing = null!, _trust = null!, _fear = null!, _affection = null!;
        TextField _field = null!;
        Button _send = null!;
        DialogueSession? _session;
        bool _locked;
        bool _needFocus;
        bool _awaitingReply;
        string? _syncedEmotion;

        public DialoguePanel Panel
        {
            get => _panel;
            set => _panel = value;
        }

        void Awake()
        {
            _document = GetComponent<UIDocument>();
            _emotion = GetComponent<EmotionBadge>();
            _relationship = GetComponent<RelationshipMeter>();
        }

        void OnDestroy()
        {
            if (_panelSettings != null) Destroy(_panelSettings);
        }

        void Update()
        {
            if (_panel == null) return;
            if (_box == null && !Build()) return;
            bool open = _panel.IsOpen;
            _box!.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (!open) { _session = null; return; }
            if (_session != _panel.Session) OnOpened(_panel.Session);
            Refresh();
        }

        bool Build()
        {
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.name = "DialogueBoxPanel";
                var theme = Resources.Load<ThemeStyleSheet>(UiKit.ThemeResource);
                if (theme != null) _panelSettings.themeStyleSheet = theme;
                _panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
                _panelSettings.sortingOrder = PanelSortingOrder;
                _document.panelSettings = _panelSettings;
            }
            var root = _document.rootVisualElement;
            if (root == null) return false;
            var kit = Resources.Load<StyleSheet>(UiKit.KitResource);
            if (kit != null) root.styleSheets.Add(kit);
            _box = BuildContent(root);
            _box.style.display = DisplayStyle.None;
            return true;
        }

        VisualElement BuildContent(VisualElement root)
        {
            var box = new VisualElement { name = RootName };
            box.AddToClassList(UiKit.Dialogue);
            var header = Row(box, UiKit.DialogueHeader);
            _name = Text(header, NpcNameName, UiKit.DialogueName);
            _memories = Text(header, BadgeName, UiKit.Badge);
            _memories.text = MemoriesText;
            _reply = Text(box, ReplyName, UiKit.DialogueReply);
            var stats = Row(box, UiKit.DialogueStats);
            _emotionLabel = Text(stats, EmotionName, UiKit.DialogueStat);
            _standing = Text(stats, StandingName, UiKit.DialogueStat);
            _trust = Text(stats, TrustName, UiKit.DialogueStat);
            _fear = Text(stats, FearName, UiKit.DialogueStat);
            _affection = Text(stats, AffectionName, UiKit.DialogueStat);
            _error = Text(box, ErrorName, UiKit.DialogueError);
            var row = Row(box, UiKit.DialogueRow);
            _field = new TextField { name = InputName, maxLength = DialogueSession.MaxInputChars };
            _field.AddToClassList(UiKit.DialogueInput);
            _field.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            row.Add(_field);
            _send = new Button(Send) { name = SendName, text = SendText };
            _send.AddToClassList(UiKit.Button);
            row.Add(_send);
            root.Add(box);
            return box;
        }

        static VisualElement Row(VisualElement parent, string cls)
        {
            var row = new VisualElement();
            row.AddToClassList(cls);
            parent.Add(row);
            return row;
        }

        static Label Text(VisualElement parent, string name, string cls)
        {
            var label = new Label { name = name };
            label.AddToClassList(cls);
            parent.Add(label);
            return label;
        }

        void OnKeyDown(KeyDownEvent e)
        {
            if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
            e.StopPropagation();
            Send();
        }

        void Send()
        {
            if (_panel == null || _locked) return;
            var error = _panel.TrySend(_field.value);
            _error.text = error ?? string.Empty;
            _error.style.display = error == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (error != null) return;
            _field.value = string.Empty;
            _awaitingReply = true;
        }

        void OnOpened(DialogueSession? session)
        {
            _session = session;
            _syncedEmotion = null;
            _locked = false;
            _awaitingReply = false;
            _needFocus = true;
            _field.value = string.Empty;
            _error.style.display = DisplayStyle.None;
            _name.text = session == null ? string.Empty : DisplayName(session.NpcId);
            _emotionLabel.text = _standing.text = _trust.text = _fear.text = _affection.text = Dash;
            if (session == null) return;
            _ = FetchEmotionAsync(session);
            _ = FetchRelationshipAsync(session);
        }

        void Refresh()
        {
            bool locked = _panel.IsWaiting || _panel.IsThinking;
            _reply.text = _panel.IsThinking ? ThinkingText : _panel.RevealedText;
            _memories.style.display = _panel.BadgeVisible ? DisplayStyle.Flex : DisplayStyle.None;
            if (locked != _locked) OnLockChanged(locked);
            if (_awaitingReply && !locked) OnReplyArrived();
            if (!locked) SyncEmotionToReply();
            if (_needFocus && !locked) TryFocus();
        }

        void OnLockChanged(bool locked)
        {
            _locked = locked;
            _field.SetEnabled(!locked);
            _send.SetEnabled(!locked);
        }

        void OnReplyArrived()
        {
            _awaitingReply = false;
            _needFocus = true;
            if (_session == null) return;
            if (_session.LastEmotion != null)
            {
                _emotion.ApplyDialogueEmotion(_session.LastEmotion);
                ShowEmotion();
            }
            _ = FetchRelationshipAsync(_session);
        }

        void SyncEmotionToReply()
        {
            var last = _session?.LastEmotion;
            if (last == null || string.Equals(last, _syncedEmotion, StringComparison.OrdinalIgnoreCase)) return;
            _syncedEmotion = last;
            _emotion.ApplyDialogueEmotion(last);
            ShowEmotion();
        }

        void ShowEmotion()
        {
            _emotionLabel.text = _emotion.Label;
            var interaction = FindFirstObjectByType<InteractionDialogue>();
            if (interaction != null) interaction.SetFaceEmotion(_emotion.Label);
        }

        void TryFocus()
        {
            _field.Focus();
            var focused = _field.panel?.focusController?.focusedElement as VisualElement;
            _needFocus = focused == null || (focused != _field && !_field.Contains(focused));
        }

        async Task FetchEmotionAsync(DialogueSession session)
        {
            try
            {
                var (transport, _) = Connect();
                await _emotion.OpenAsync(transport, session.NpcId);
                if (session == _session) ShowEmotion();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DialogueBox] emotion of {session.NpcId} unavailable: {e.Message}");
                if (session == _session) _emotionLabel.text = Dash;
            }
        }

        async Task FetchRelationshipAsync(DialogueSession session)
        {
            try
            {
                var (transport, playerId) = Connect();
                await _relationship.RefreshAsync(transport, session.NpcId, playerId);
                if (session != _session) return;
                _standing.text = StandingText(_relationship.Standing);
                _trust.text = "Trust " + _relationship.Trust;
                _fear.text = "Fear " + _relationship.Fear;
                _affection.text = "Affection " + _relationship.Affection;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DialogueBox] relationship with {session.NpcId} unavailable: {e.Message}");
                if (session != _session) return;
                _standing.text = _trust.text = _fear.text = _affection.text = Dash;
            }
        }

        static (RestTransport, string) Connect()
        {
            var config = PlayableSceneWiring.LoadConfig();
            return (PlayableSceneWiring.CreateTransport(config), config.PlayerId);
        }

        static string StandingText(Standing standing)
        {
            var text = standing.ToString().ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        static string DisplayName(string npcId)
        {
            var head = npcId.Split('_')[0];
            return char.ToUpperInvariant(head[0]) + head.Substring(1);
        }
    }
}
