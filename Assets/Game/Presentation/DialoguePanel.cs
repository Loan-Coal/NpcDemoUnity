using System.Collections;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Greybox dialogue panel: opens on E near an NPC, reveals the NPC reply character by character,
    /// and shows the memories badge when the last response recalled any memories.</summary>
    public sealed class DialoguePanel : MonoBehaviour
    {
        /// <summary>Characters revealed per second.</summary>
        public const float CharsPerSecond = 12f;

        /// <summary>True while a reply is being revealed.</summary>
        public bool IsRevealing => _revealCoroutine != null;

        /// <summary>The full reply being (or last) revealed.</summary>
        public string FullReply { get; private set; } = string.Empty;

        /// <summary>How long the memories badge stays visible after a reply with recalled memories.</summary>
        public const float BadgeDisplaySeconds = 5f;

        DialogueSession? _session;
        Coroutine? _revealCoroutine;
        Coroutine? _badgeCoroutine;

        /// <summary>The bound session; null before the first <see cref="Open"/>.</summary>
        public DialogueSession? Session => _session;

        /// <summary>True while the panel is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Revealed prefix of the current NPC reply.</summary>
        public string RevealedText { get; private set; } = string.Empty;

        /// <summary>True while the memories badge should be visible.</summary>
        public bool BadgeVisible { get; private set; }

        /// <summary>True while the NPC is in the thinking state (waiting with no reply yet).</summary>
        public bool IsThinking { get; private set; }

        /// <summary>True while the session is awaiting an engine reply (input is locked).</summary>
        public bool IsWaiting => _session?.IsWaiting ?? false;

        /// <summary>Binds to <paramref name="session"/> and opens the panel. When <paramref name="openingLine"/>
        /// is provided it is revealed character by character as the NPC's first line (proactive intent).</summary>
        public void Open(DialogueSession session, string? openingLine = null)
        {
            _session = session;
            IsOpen = true;
            IsThinking = false;
            RevealedText = string.Empty;
            BadgeVisible = false;
            StopReveal();
            if (!string.IsNullOrEmpty(openingLine))
                _revealCoroutine = StartCoroutine(RevealText(openingLine!));
        }

        /// <summary>Closes the panel and cancels any active reveal or badge coroutines.</summary>
        public void Close()
        {
            IsOpen = false;
            StopReveal();
            StopBadge();
        }

        /// <summary>
        /// Validates <paramref name="message"/> and starts the send/reveal cycle when valid.
        /// Returns null on success, or a human-readable error string when validation fails or the
        /// panel is not open.
        /// </summary>
        public string? TrySend(string message)
        {
            if (_session == null || !IsOpen) return "Panel is not open.";
            var error = DialogueSession.ValidateInput(message);
            if (error != null) return error;
            IsThinking = true;
            RevealedText = string.Empty;
            StopReveal();
            StopBadge();
            StartCoroutine(SendAndReveal(message));
            return null;
        }

        IEnumerator SendAndReveal(string message)
        {
            var task = _session!.SendAsync(message);
            while (!task.IsCompleted) yield return null;
            IsThinking = false;
            if (_session.LastReplyWords.Length > 0)
                _revealCoroutine = StartCoroutine(RevealText(string.Join(" ", _session.LastReplyWords)));
            if (_session.MemoriesRecalled.Count > 0)
                _badgeCoroutine = StartCoroutine(ShowBadge());
        }

        IEnumerator RevealText(string text)
        {
            FullReply = text;
            RevealedText = string.Empty;
            var step = new WaitForSeconds(1f / CharsPerSecond);
            for (int i = 1; i <= text.Length; i++)
            {
                RevealedText = text.Substring(0, i);
                yield return step;
            }
            _revealCoroutine = null;
        }

        IEnumerator ShowBadge()
        {
            BadgeVisible = true;
            yield return new WaitForSeconds(BadgeDisplaySeconds);
            BadgeVisible = false;
            _badgeCoroutine = null;
        }

        void StopReveal()
        {
            if (_revealCoroutine == null) return;
            StopCoroutine(_revealCoroutine);
            _revealCoroutine = null;
        }

        void StopBadge()
        {
            if (_badgeCoroutine == null) return;
            StopCoroutine(_badgeCoroutine);
            _badgeCoroutine = null;
        }
    }
}
