using System.IO;
using Newtonsoft.Json;
using NUnit.Framework;
using NpcDemo.EngineApi.Generated.Model;
using UnityEngine;

namespace NpcDemo.Tests.EditMode
{
    /// <summary>Pins the generated DTOs to a payload recorded from the live engine.</summary>
    public class GeneratedDtoTests
    {
        const string FixturesFolder = "Game/Tests/EditMode/Fixtures";

        static string ReadFixture(string fileName) =>
            File.ReadAllText(Path.Combine(Application.dataPath, FixturesFolder, fileName));

        [Test]
        public void DialogueResponse_Deserializes_RecordedPayload()
        {
            var envelope = JsonConvert.DeserializeObject<OkEnvelopeDialogueResponse>(ReadFixture("dialogue_ok.json"));

            Assert.That(envelope.Success, Is.True);
            Assert.That(envelope.Data.NpcResponse, Does.StartWith("Good evening to you."));
            Assert.That(envelope.Data.SessionId, Is.EqualTo("player_demo:mira_innkeeper"));
            Assert.That(envelope.Data.RelationDeltas.Trust, Is.EqualTo(0));
            Assert.That(envelope.Data.LearnedFacts, Has.Count.EqualTo(1));
        }
    }
}
