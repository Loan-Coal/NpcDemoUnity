using System.Text;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Shows the QuestLog's active and completed quests as plain text; holds no quest logic.</summary>
    public sealed class QuestLogView : MonoBehaviour
    {
        const string ActiveHeader = "Active";
        const string CompletedHeader = "Completed";

        QuestLog? _log;
        string _text = string.Empty;

        public string Text => _text;

        public void Bind(QuestLog log)
        {
            _log = log;
            Redraw();
        }

        public void Redraw()
        {
            var sb = new StringBuilder();
            if (_log != null)
            {
                sb.AppendLine(ActiveHeader);
                foreach (var q in _log.Active) sb.AppendLine("- " + q.Title);
                sb.AppendLine(CompletedHeader);
                foreach (var q in _log.Completed) sb.AppendLine("- " + q.Title);
            }
            _text = sb.ToString();
        }
    }
}
