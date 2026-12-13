using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NpcDemo.EngineApi;
using NpcDemo.Presentation;
using NpcDemo.Presentation.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>G7.10 review stills: the whole screen (scene and dialogue box) with the box open, thinking and
    /// showing the reply. Rewrites docs/review/G7.10 on every run.</summary>
    public class DialogueBoxStillsTests : InputTestFixture
    {
        const string ScenePath = "Assets/Scenes/Thornfield.unity";
        const string LiraId = "lira_fence";
        const string ReviewDir = "docs/review/G7.10";
        const string Message = "Good evening. Busy night?";
        const float StartDistance = 1.5f;
        const float SlowFrameSec = 0.1f;
        const int MaxWaitFrames = 400;
        const int SettleFrames = 5;

        Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
        }

        public override void TearDown()
        {
            Time.captureDeltaTime = 0f;
            PlayableSceneWiring.TransportOverride = null;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator Open_Thinking_And_Reply_Stills_Show_Scene_And_Box()
        {
#if UNITY_EDITOR
            var sender = new Sender(File.ReadAllText(Path.Combine(
                Application.dataPath, "Game/Tests/EditMode/Fixtures/dialogue_ok.json")));
            PlayableSceneWiring.TransportOverride = new RestTransport(
                new EngineConfig { BaseUrl = "http://test-host", ApiKey = "test" }, sender);
            Time.captureDeltaTime = SlowFrameSec;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return new WaitForFixedUpdate();

            var lira = Object.FindObjectsByType<NpcMarker>(FindObjectsSortMode.None).First(m => m.NpcId == LiraId);
            var player = GameObject.FindWithTag("Player");
            var panel = Object.FindFirstObjectByType<DialoguePanel>(FindObjectsInactive.Include);
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false;
            player.transform.position = lira.transform.position + new Vector3(0f, 0.1f, -StartDistance);
            player.transform.rotation = Quaternion.identity;
            cc.enabled = true;
            yield return null;
            yield return new WaitForFixedUpdate();

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.E));
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            for (int i = 0; i < SettleFrames * 2; i++) yield return null;
            Assert.That(panel.IsOpen, Is.True, "E opens the panel");
            var field = Object.FindFirstObjectByType<DialogueBox>().GetComponent<UIDocument>()
                .rootVisualElement.Q<TextField>(DialogueBox.InputName);
            field.value = "";
            yield return Capture("open");

            sender.Hold = true;
            Assert.That(panel.TrySend(Message), Is.Null);
            for (int i = 0; i < SettleFrames; i++) yield return null;
            yield return Capture("thinking");

            sender.Release();
            for (int i = 0; i < MaxWaitFrames && (panel.IsThinking || panel.IsRevealing || panel.RevealedText.Length == 0); i++)
                yield return null;
            yield return Capture("reply");
#else
            Assert.Ignore("needs the Editor's scene loader");
            yield break;
#endif
        }

#if UNITY_EDITOR
        static RenderTexture _uiTexture;

        static IEnumerator Capture(string name)
        {
            var settings = Object.FindFirstObjectByType<DialogueBox>().GetComponent<UIDocument>().panelSettings;
            if (_uiTexture == null)
            {
                _uiTexture = new RenderTexture(DialogueCameraRig.Width, DialogueCameraRig.Height, 24,
                    RenderTextureFormat.ARGB32);
                settings.targetTexture = _uiTexture;
                settings.clearColor = true;
                settings.colorClearValue = Color.clear;
            }
            yield return null;
            yield return null;
            DialogueCameraRig.SaveRender(Camera.main, ReviewDir, name);

            var path = Path.Combine(ReviewDir, name + ".png");
            var scene = new Texture2D(2, 2, TextureFormat.RGB24, false);
            scene.LoadImage(File.ReadAllBytes(path));
            var ui = new Texture2D(_uiTexture.width, _uiTexture.height, TextureFormat.RGBA32, false);
            RenderTexture.active = _uiTexture;
            ui.ReadPixels(new Rect(0, 0, _uiTexture.width, _uiTexture.height), 0, 0);
            RenderTexture.active = null;
            var scenePixels = scene.GetPixels32();
            var uiPixels = ui.GetPixels32();
            for (int i = 0; i < scenePixels.Length; i++)
            {
                var u = uiPixels[i];
                float a = u.a / 255f;
                var c = scenePixels[i];
                scenePixels[i] = new Color32(
                    (byte)(u.r * a + c.r * (1f - a)), (byte)(u.g * a + c.g * (1f - a)),
                    (byte)(u.b * a + c.b * (1f - a)), 255);
            }
            scene.SetPixels32(scenePixels);
            File.WriteAllBytes(path, scene.EncodeToPNG());
            Object.DestroyImmediate(scene);
            Object.DestroyImmediate(ui);
        }

        sealed class Sender : IHttpSender
        {
            const string EmptyOk = "{\"success\":true,\"data\":{}}";
            readonly string _body;
            readonly TaskCompletionSource<bool> _gate = new TaskCompletionSource<bool>();
            public bool Hold;
            public Sender(string body) { _body = body; }
            public void Release() => _gate.TrySetResult(true);

            public async Task<(int, string)> SendAsync(string method, string url, string jsonBody,
                IReadOnlyDictionary<string, string> headers, int timeoutSeconds, CancellationToken ct)
            {
                if (!(method == "POST" && url.EndsWith("/v1/dialogue"))) return (200, EmptyOk);
                if (Hold) await _gate.Task;
                return (200, _body);
            }
        }
#endif
    }
}
