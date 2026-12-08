using System.Collections;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Greybox dialogue panel: opens on E near an NPC, reveals the NPC reply word by word,
    /// and shows the memories badge when the last response recalled any memories.</summary>
    public sealed class DialoguePanel : MonoBehaviour
    {
        /// <summary>Seconds between each revealed word (20 ms).</summary>
        public const float SecondsPerWord = 0.02f;

        /// <summary>How long the memories badge stays visible after a reply with recalled memories.</summary>
        public const float BadgeDisplaySeconds = 5f;

        DialogueSession? _session;
        Coroutine? _revealCoroutine;
        Coroutine? _badgeCoroutine;

        /// <summary>True while the panel is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Words revealed so far in the current NPC reply, joined by a space.</summary>
        public string RevealedText { get; private set; } = string.Empty;

        /// <summary>True while the memories badge should be visible.</summary>
        public bool BadgeVisible { get; private set; }

        /// <summary>True while the NPC is in the thinking state (waiting with no reply yet).</summary>
        public bool IsThinking { get; private set; }

        /// <summary>True while the session is awaiting an engine reply (input is locked).</summary>
        public bool IsWaiting => _session?.IsWaiting ?? false;

        /// <summary>Binds to <paramref name="session"/> and opens the panel. When <paramref name="openingLine"/>
        /// is provided it is revealed word-by-word as the NPC's first line (proactive intent).</summary>
        public void Open(DialogueSession session, string? openingLine = null)
        {
            _session = session;
            IsOpen = true;
            IsThinking = false;
            RevealedText = string.Empty;
            BadgeVisible = false;
            StopReveal();
            if (!string.IsNullOrEmpty(openingLine))
                _revealCoroutine = StartCoroutine(RevealWords(openingLine!.Split(' ', System.StringSplitOptions.RemoveEmptyEntries)));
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
                _revealCoroutine = StartCoroutine(RevealWords(_session.LastReplyWords));
            if (_session.MemoriesRecalled.Count > 0)
                _badgeCoroutine = StartCoroutine(ShowBadge());
        }

        IEnumerator RevealWords(string[] words)
        {
            RevealedText = string.Empty;
            for (int i = 0; i < words.Length; i++)
            {
                RevealedText = string.Join(" ", words, 0, i + 1);
                yield return new WaitForSeconds(SecondsPerWord);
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
