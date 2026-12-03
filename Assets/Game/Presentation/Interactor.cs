using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>Detects nearby NPCs and raises events on E (interact) or Tab (journal).</summary>
    public sealed class Interactor : MonoBehaviour
    {
        [SerializeField] float _range = 2.5f;

        public event Action InteractRequested;
        public event Action JournalRequested;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.eKey.wasPressedThisFrame)   TryInteract();
            if (kb.tabKey.wasPressedThisFrame) JournalRequested?.Invoke();
        }

        public void TryInteract()
        {
            var cols = Physics.OverlapSphere(transform.position, _range);
            foreach (var col in cols)
            {
                if (col.GetComponentInParent<NpcMarker>() != null)
                {
                    InteractRequested?.Invoke();
                    return;
                }
            }
        }
    }
}
