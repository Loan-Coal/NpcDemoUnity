// Read by `unity command script eval --file AgentScripts/SmokeProbe.cs` while the Smoke scene plays
// (docs/AGENT_PLAYBOOK.md). Outside Assets/ on purpose: Unity does not compile it into the project.
var capsule = UnityEngine.GameObject.Find("SmokeCapsule");
var text = UnityEngine.GameObject.Find("SmokeText").GetComponent<UnityEngine.UI.Text>();
return $"playing={UnityEngine.Application.isPlaying} frame={UnityEngine.Time.frameCount} " +
       $"capsule={capsule.transform.position} text={text.text} cam={UnityEngine.Camera.main.name}";
