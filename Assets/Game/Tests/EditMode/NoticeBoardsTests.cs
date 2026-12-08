using System;
using NpcDemo.Game;
using NUnit.Framework;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>The authored notice-board text is complete: every board reads back at every rumor tier and
    /// carries the town name (docs/GAME_DESIGN.md §10, Thornfield in all authored text).</summary>
    public class NoticeBoardsTests
    {
        [Test]
        public void Each_Board_Reads_Its_Text_At_Every_Tier()
        {
            var boards = NoticeBoards.Load(NoticeBoards.DataPath);

            Assert.That(boards.boards, Is.Not.Empty, "the data declares at least one board");
            foreach (var board in boards.boards)
            {
                Assert.That(board.id, Is.Not.Null.And.Not.Empty, "every board has an id");
                Assert.That(board.locationId, Is.Not.Null.And.Not.Empty, $"{board.id} names a location");
                Assert.That(board.tiers.Count, Is.EqualTo(NoticeBoards.TierCount),
                    $"{board.id} has {NoticeBoards.TierCount} rumor tiers");

                foreach (RumorTier tier in Enum.GetValues(typeof(RumorTier)))
                {
                    var text = boards.TextFor(board.id, tier);
                    Assert.That(text, Is.Not.Null.And.Not.Empty, $"{board.id} reads text at tier {tier}");
                }

                Assert.That(board.tiers.Exists(t => t.Contains("Thornfield")), Is.True,
                    $"{board.id} names the town Thornfield");
            }
        }

        [Test]
        public void Boards_Cover_The_Three_Public_Locations()
        {
            var boards = NoticeBoards.Load(NoticeBoards.DataPath);

            Assert.That(boards.boards.Count, Is.EqualTo(3),
                "one board per public location (tavern, market, barracks)");
            foreach (var locationId in new[] { "loc_tavern", "loc_market_square", "loc_guard_barracks" })
            {
                Assert.That(boards.boards.Exists(b => b.locationId == locationId), Is.True,
                    $"a board stands in {locationId}");
            }
        }

        [Test]
        public void Unknown_Board_Throws()
        {
            var boards = NoticeBoards.Load(NoticeBoards.DataPath);

            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(
                () => boards.TextFor("board_does_not_exist", RumorTier.PreWar));
        }
    }
}
