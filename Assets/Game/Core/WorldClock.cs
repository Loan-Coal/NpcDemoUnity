using System;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;

namespace NpcDemo.Game
{
    /// <summary>
    /// Advances the engine clock once per arrival at a new, non-back-room location and fires
    /// <see cref="OnArrival"/> with the response tick. The tick is always from the response; callers
    /// never assume a delta (ISSUE-008).
    /// </summary>
    public sealed class WorldClock
    {
        /// <summary>Fires after the engine clock advances: (tickId, arrivalLine?) where arrivalLine is null for
        /// locations without an authored line.</summary>
        public event Action<int, string?>? OnArrival;

        public event Action<string>? OnLocationEntered;

        readonly RestTransport _transport;
        string? _currentLocationId;
        string? _lastEnteredId;

        /// <summary>Constructs a WorldClock that uses <paramref name="transport"/> to advance the engine clock.</summary>
        public WorldClock(RestTransport transport, string? startLocationId = null)
        {
            _transport = transport;
            _currentLocationId = startLocationId;
        }

        /// <summary>
        /// Called when the player enters <paramref name="locationId"/>. Posts one advance tick unless
        /// <paramref name="isBackRoom"/> is true or the player is already at this location.
        /// Returns the new tick_id from the response, or null when no tick was posted.
        /// </summary>
        public async Task<int?> EnterLocationAsync(
            string locationId, bool isBackRoom, string? arrivalLine, CancellationToken ct = default)
        {
            if (locationId != _lastEnteredId)
            {
                _lastEnteredId = locationId;
                OnLocationEntered?.Invoke(locationId);
            }

            if (isBackRoom) return null;
            if (locationId == _currentLocationId) return null;

            _currentLocationId = locationId;
            var tickId = await _transport.SendClockAdvanceAsync(ct);
            OnArrival?.Invoke(tickId, arrivalLine);
            return tickId;
        }
    }
}
