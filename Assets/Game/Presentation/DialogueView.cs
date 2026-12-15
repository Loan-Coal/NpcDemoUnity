using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NpcDemo.Presentation
{
    /// <summary>While the dialogue panel is open, cuts to the NPC's face and bust and hides the player; Escape closes it.</summary>
    public sealed class DialogueView : MonoBehaviour
    {
        const int OpenPriority = 100;
        const int ClosedPriority = -100;

        [SerializeField] DialoguePanel _panel = null!;
        [SerializeField] DialogueCamera _dialogueCamera = null!;

        readonly List<Renderer> _hidden = new List<Renderer>();
        bool _showing;
        NpcBody? _body;

        public DialoguePanel Panel
        {
            get => _panel;
            set => _panel = value;
        }

        public DialogueCamera DialogueCamera
        {
            get => _dialogueCamera;
            set => _dialogueCamera = value;
        }

        void Start()
        {
            SetPriority(ClosedPriority);
            var main = Camera.main;
            var brain = main != null ? main.GetComponent<CinemachineBrain>() : null;
            if (brain != null) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        }

        void Update()
        {
            if (_panel == null || _dialogueCamera == null) return;
            if (_panel.IsOpen && !_showing) Show();
            else if (!_panel.IsOpen && _showing) Hide();
            if (_showing && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _panel.Close();
                Hide();
            }
        }

        void OnDisable()
        {
            if (_showing) Hide();
        }

        void Show()
        {
            var player = GameObject.FindWithTag("Player");
            var npc = player != null ? player.GetComponent<InteractionDialogue>()?.CurrentNpc : null;
            if (npc == null) return;
            _showing = true;
            _body = npc.GetComponent<NpcBody>();
            float turn = _body != null ? _body.BeginDialogue(player!.transform, _dialogueCamera.transform) : 0f;
            _dialogueCamera.ActivateFor(npc.transform, turn);
            SetPriority(OpenPriority);
            foreach (var r in player!.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                r.enabled = false;
                _hidden.Add(r);
            }
        }

        void Hide()
        {
            _showing = false;
            if (_body != null) _body.EndDialogue();
            _body = null;
            SetPriority(ClosedPriority);
            foreach (var r in _hidden)
                if (r != null) r.enabled = true;
            _hidden.Clear();
        }

        void SetPriority(int value)
        {
            if (_dialogueCamera == null) return;
            var cm = _dialogueCamera.GetComponent<CinemachineCamera>();
            var p = cm.Priority;
            p.Enabled = true;
            p.Value = value;
            cm.Priority = p;
        }
    }
}
