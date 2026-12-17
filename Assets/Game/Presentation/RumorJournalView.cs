using System.Text;
using NpcDemo.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>Shows the RumorJournal cards as plain text, linked retellings listed under each card; Tab toggles it.</summary>
    public sealed class RumorJournalView : MonoBehaviour
    {
        public event System.Action? OnToggled;

        RumorJournal? _journal;
        string _text = string.Empty;

        public string Text => _text;
        public bool IsOpen { get; private set; }

        public void Bind(RumorJournal journal)
        {
            _journal = journal;
            Redraw();
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            if (IsOpen) Redraw();
            OnToggled?.Invoke();
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) Toggle();
        }

        public void Redraw()
        {
            var sb = new StringBuilder();
            if (_journal != null)
            {
                foreach (var card in _journal.Cards)
                {
                    sb.AppendLine(card.SourceCharacterId + " (" + card.DistortionLevel + "%): " + card.Account);
                    foreach (var other in card.LinkedCards) sb.AppendLine("  linked: " + other.SourceCharacterId);
                }
            }
            _text = sb.ToString();
        }
    }
}
