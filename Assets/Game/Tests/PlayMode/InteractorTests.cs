using System.Collections;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NpcDemo.Tests.PlayMode
{
    public class InteractorTests
    {
        [UnityTest]
        public IEnumerator E_Near_Npc_Raises_Interact()
        {
            var playerGo = new GameObject("Player");
            var interactor = playerGo.AddComponent<Interactor>();
            playerGo.transform.position = Vector3.zero;

            var npcGo = new GameObject("Npc");
            npcGo.AddComponent<NpcMarker>();
            npcGo.AddComponent<SphereCollider>();
            npcGo.transform.position = new Vector3(0f, 0f, 1.5f); // within default 2.5 m range

            bool raised = false;
            interactor.InteractRequested += () => raised = true;

            yield return null;
            yield return new WaitForFixedUpdate();

            interactor.TryInteract();

            Assert.IsTrue(raised, "InteractRequested must fire when an NPC is within interaction range");

            Object.Destroy(playerGo);
            Object.Destroy(npcGo);
        }
    }
}
