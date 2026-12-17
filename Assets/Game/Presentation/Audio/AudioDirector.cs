using NpcDemo.Game;
using UnityEngine;

namespace NpcDemo.Presentation
{
    /// <summary>Plays location ambience and the four UI sounds.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public AudioClip? AmbTavern;
        public AudioClip? AmbMarket;
        public AudioClip? AmbBarracks;
        public AudioClip? UiQuestAccepted;
        public AudioClip? UiJournal;
        public AudioClip? UiTrustGained;
        public AudioClip? UiForkConfirmed;

        public AudioClip? CurrentAmbience { get; private set; }
        public AudioClip? LastUiClip { get; private set; }
        public int UiPlayCount { get; private set; }

        public void Bind(WorldClock clock, QuestLog quests, RumorJournalView journal,
            RelationshipMeter meter, FactionFork fork)
        {
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true;
            _ambience.playOnAwake = false;
            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false;

            clock.OnLocationEntered += SetAmbience;
            quests.OnQuestAccepted += () => PlayUi(UiQuestAccepted);
            journal.OnToggled += () => PlayUi(UiJournal);
            meter.OnTrustGained += () => PlayUi(UiTrustGained);
            fork.OnChoiceConfirmed += () => PlayUi(UiForkConfirmed);
        }

        AudioSource _ambience = null!;
        AudioSource _ui = null!;

        void SetAmbience(string locationId)
        {
            CurrentAmbience = locationId switch
            {
                "loc_tavern" or "loc_tavern_backroom" => AmbTavern,
                "loc_market_square" => AmbMarket,
                "loc_guard_barracks" => AmbBarracks,
                _ => null,
            };
            _ambience.clip = CurrentAmbience;
            if (CurrentAmbience != null) _ambience.Play();
            else _ambience.Stop();
        }

        void PlayUi(AudioClip? clip)
        {
            LastUiClip = clip;
            UiPlayCount++;
            if (clip != null) _ui.PlayOneShot(clip);
        }
    }
}
