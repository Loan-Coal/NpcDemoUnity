using System.Text;
using System.Threading.Tasks;
using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Shows the fork and Aldric's quoted prices, forwards the choice to FactionFork.</summary>
    public sealed class FactionForkView : MonoBehaviour
    {
        FactionFork? _fork;

        public string Text { get; private set; } = string.Empty;
        public bool IsLocked { get; private set; }

        public void Bind(FactionFork fork)
        {
            _fork = fork;
            Redraw();
        }

        public void Redraw()
        {
            if (_fork == null) return;
            var sb = new StringBuilder();
            sb.AppendLine(_fork.IsFinal ? "Chosen: " + _fork.ChosenChoiceId : "Choose: aldric or lira");
            foreach (var o in _fork.ForSale) sb.AppendLine("Buy " + o.Name + " " + o.Price);
            foreach (var o in _fork.WouldBuy) sb.AppendLine("Sell " + o.Name + " " + o.Price);
            if (_fork.PlayerBalance != null) sb.AppendLine("Your coin " + _fork.PlayerBalance);
            Text = sb.ToString();
        }

        public async Task<bool> ChooseAsync(string choiceId)
        {
            if (_fork == null || IsLocked) return false;
            var ok = await _fork.ChooseAsync(choiceId);
            if (ok) IsLocked = true;
            Redraw();
            return ok;
        }
    }
}
