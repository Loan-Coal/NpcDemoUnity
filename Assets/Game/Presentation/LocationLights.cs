using System;
using System.Collections.Generic;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Keeps one location's key light on at a time; the world light is on only where a location has no key light.</summary>
    public sealed class LocationLights : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string LocationId = string.Empty;
            public Light? KeyLight;
        }

        [SerializeField] List<Entry> _entries = new();
        [SerializeField] Light? _worldLight;

        public List<Entry> Entries => _entries;

        public Light? WorldLight
        {
            get => _worldLight;
            set => _worldLight = value;
        }

        public void Show(string locationId)
        {
            var hasKey = false;
            foreach (var entry in _entries)
            {
                if (entry.KeyLight == null) continue;
                var current = entry.LocationId == locationId;
                entry.KeyLight.enabled = current;
                hasKey |= current;
            }
            if (_worldLight != null) _worldLight.enabled = !hasKey;
        }
    }
}
