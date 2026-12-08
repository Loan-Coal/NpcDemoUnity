using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NpcDemo.Game
{
    /// <summary>
    /// How widely the northern-skirmish rumor has spread, in authoring order. A notice board shows the text of
    /// its current tier; the world clock advances the tier as ticks pass (docs/GAME_DESIGN.md §10, wired in a later
    /// task). The values are ordinal so the tier doubles as an index into <see cref="NoticeBoards.Board.tiers"/>.
    /// </summary>
    public enum RumorTier
    {
        /// <summary>Before any war news reaches Thornfield: ordinary town notices.</summary>
        PreWar = 0,

        /// <summary>First reports off the north road; the watch starts asking questions.</summary>
        Spreading = 1,

        /// <summary>The distorted retelling that has taken over the square.</summary>
        Distorted = 2,
    }

    /// <summary>
    /// The authored notice-board text read from <c>Assets/Game/Data/notice_boards.json</c>: one board per public
    /// location, each with <see cref="TierCount"/> rumor tiers. Static authored content (docs/GAME_DESIGN.md §10), never from
    /// the engine. A plain serializable DTO for <see cref="JsonUtility"/>, so the public fields are the
    /// intentional boundary shape.
    /// </summary>
    [Serializable]
    public sealed class NoticeBoards
    {
        /// <summary>Project-relative path of the authored notice-board data.</summary>
        public const string DataPath = "Assets/Game/Data/notice_boards.json";

        /// <summary>The number of rumor tiers every board carries (one per <see cref="RumorTier"/> value).</summary>
        public const int TierCount = 3;

        /// <summary>The boards, in authoring order.</summary>
        public List<Board> boards = new();

        /// <summary>One notice board: the authored text for every rumor tier at one location.</summary>
        [Serializable]
        public sealed class Board
        {
            /// <summary>Stable board id (e.g. <c>board_market</c>).</summary>
            public string id;

            /// <summary>Id of the location this board stands in (e.g. <c>loc_market_square</c>).</summary>
            public string locationId;

            /// <summary>Human-readable name for the examine panel.</summary>
            public string displayName;

            /// <summary>The authored text per tier, indexed by <see cref="RumorTier"/>; exactly
            /// <see cref="TierCount"/> entries.</summary>
            public List<string> tiers = new();
        }

        /// <summary>
        /// Reads and parses the notice-board JSON at <paramref name="path"/> (project-relative). Throws when the
        /// file is missing or declares no boards, so broken data fails loudly at load time.
        /// </summary>
        public static NoticeBoards Load(string path)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"NoticeBoards: data file not found at {path}");
            }

            var data = JsonUtility.FromJson<NoticeBoards>(File.ReadAllText(path));
            if (data?.boards == null || data.boards.Count == 0)
            {
                throw new InvalidOperationException($"NoticeBoards: {path} declares no boards");
            }

            return data;
        }

        /// <summary>Returns the board with <paramref name="boardId"/>, or throws when none matches.</summary>
        public Board Find(string boardId)
        {
            var board = boards.Find(b => b.id == boardId);
            if (board == null)
            {
                throw new KeyNotFoundException($"NoticeBoards: no board with id '{boardId}'");
            }

            return board;
        }

        /// <summary>
        /// The authored text a board shows at <paramref name="tier"/>. Throws when the board is unknown or has no
        /// text authored for that tier, so a gap in the data is caught by the examine path, not shown blank.
        /// </summary>
        public string TextFor(string boardId, RumorTier tier)
        {
            var board = Find(boardId);
            var index = (int)tier;
            if (index < 0 || index >= board.tiers.Count || string.IsNullOrEmpty(board.tiers[index]))
            {
                throw new InvalidOperationException(
                    $"NoticeBoards: board '{boardId}' has no text for tier {tier}");
            }

            return board.tiers[index];
        }
    }
}
