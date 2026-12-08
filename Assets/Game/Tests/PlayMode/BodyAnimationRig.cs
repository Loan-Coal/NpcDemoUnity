using System.Collections;
using System.Collections.Generic;
using System.IO;
using NpcDemo.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode
{
    /// <summary>
    /// G7.2a review rig: the real lira_fence body on a floor, driven through the production path (NpcBody and
    /// NpcAnimator with the real controller from Resources), filmed from the front three-quarter. Renders moments
    /// of a state into one strip.
    /// </summary>
    public sealed class BodyAnimationRig
    {
        public const string LiraPath = "Assets/Art/Characters/lira_fence/character.fbx";
        public const int PanelWidth = 480, PanelHeight = 720;
        const string ControllerName = "NpcAnimatorController";
        const float Fov = 30f, FrameMargin = 0.53f, CameraYaw = 215f, CameraPitch = 8f;
        const float FloorSize = 8f, CheckerCells = 16f, CheckerLight = 0.52f, CheckerDark = 0.36f;
        const int CheckerPixels = 64;
        const float KeyIntensity = 1.3f, KeyPitch = 35f, KeyYaw = -30f;
        const int DividerWidth = 4;
        const float EnterTimeout = 2f, SettleAfterEnter = 0.15f;
        static readonly Color Backdrop = new Color(0.30f, 0.32f, 0.35f);

        readonly DialogueCameraRig _ambient = new DialogueCameraRig();
        readonly List<Object> _spawned = new List<Object>();

        public GameObject Body { get; private set; }
        public Animator Animator { get; private set; }
        public NpcBody Npc { get; private set; }
        public NpcAnimator Na { get; private set; }
        public Camera Cam { get; private set; }
        public PoseSnapshot Bind { get; private set; }

        public static RuntimeAnimatorController LoadController() =>
            Resources.Load<RuntimeAnimatorController>(ControllerName);

        public void Spawn() => Spawn(LiraPath);

        public void Spawn(string bodyPath)
        {
            _ambient.Begin();
            Body = Object.Instantiate(DialogueCameraRig.LoadPrefab(bodyPath), Vector3.zero, Quaternion.identity);
            _spawned.Add(Body);
            Animator = Body.GetComponentInChildren<Animator>();
            Bind = PoseSnapshot.Take(Animator);
            MakeFloor();
            MakeKey();
            Cam = MakeCamera();
            Animator.runtimeAnimatorController = LoadController();
            Npc = Animator.gameObject.AddComponent<NpcBody>();
            Na = Animator.GetComponent<NpcAnimator>();
        }

        public void Dispose()
        {
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            _ambient.End();
        }

        /// <summary>Waits until the Animator has fully entered the state (its blend is over), failing after a timeout.</summary>
        public IEnumerator EnterState(NpcBodyState state, float timeout = EnterTimeout)
        {
            Npc.State = state;
            float until = Time.realtimeSinceStartup + timeout;
            while (Time.realtimeSinceStartup < until)
            {
                if (Animator.GetCurrentAnimatorStateInfo(0).IsName(state.ToString()) && !Animator.IsInTransition(0)) break;
                yield return null;
            }
            Assert.That(Animator.GetCurrentAnimatorStateInfo(0).IsName(state.ToString()) && !Animator.IsInTransition(0),
                Is.True, $"Animator entered {state} within {timeout} s");
            yield return new WaitForSeconds(SettleAfterEnter);
        }

        public void Track(Object o) => _spawned.Add(o);

        /// <summary>Puts a state's clip at a point of its loop (0..1) right now, through the production IK pass.</summary>
        public void PoseAt(NpcBodyState state, float normalizedTime)
        {
            Animator.Play(state.ToString(), 0, normalizedTime);
            Animator.Update(0f);
        }

        void MakeFloor()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "ReviewFloor";
            floor.transform.localScale = Vector3.one * (FloorSize / 10f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var checker = MakeChecker();
            mat.SetTexture("_BaseMap", checker);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0f);
            mat.mainTextureScale = Vector2.one * CheckerCells;
            floor.GetComponent<Renderer>().sharedMaterial = mat;
            _spawned.Add(floor); _spawned.Add(mat); _spawned.Add(checker);
        }

        static Texture2D MakeChecker()
        {
            var tex = new Texture2D(CheckerPixels, CheckerPixels, TextureFormat.RGB24, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            int half = CheckerPixels / 2;
            for (int y = 0; y < CheckerPixels; y++)
                for (int x = 0; x < CheckerPixels; x++)
                    tex.SetPixel(x, y, ((x < half) ^ (y < half)) ? Color.white * CheckerLight : Color.white * CheckerDark);
            tex.Apply();
            return tex;
        }

        void MakeKey()
        {
            var go = new GameObject("Key");
            _spawned.Add(go);
            go.transform.rotation = Quaternion.Euler(KeyPitch, KeyYaw + CameraYaw + 180f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = KeyIntensity;
            l.shadows = LightShadows.Soft;
        }

        Camera MakeCamera()
        {
            var bounds = Body.GetComponentInChildren<SkinnedMeshRenderer>().bounds;
            foreach (var r in Body.GetComponentsInChildren<SkinnedMeshRenderer>()) bounds.Encapsulate(r.bounds);
            float distance = bounds.size.y * FrameMargin / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            var offset = Quaternion.Euler(CameraPitch, CameraYaw, 0f) * Vector3.forward * distance;
            var go = new GameObject("ReviewCam");
            _spawned.Add(go);
            go.transform.position = bounds.center + offset;
            go.transform.LookAt(bounds.center);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.fieldOfView = Fov;
            cam.aspect = (float)PanelWidth / PanelHeight;
            return cam;
        }

        /// <summary>Renders the camera now into a new panel texture.</summary>
        public Texture2D RenderPanel() => RenderPanel(Cam);

        /// <summary>Renders a view of the upper body: the camera looks at a point from a yaw (215 = from the front) and
        /// frames a vertical span of the given height in metres, so hands and sleeves fill the panel.</summary>
        public Texture2D RenderCloseUp(Vector3 centre, float span, float yaw, float pitch = CameraPitch)
        {
            var go = new GameObject("CloseUpCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.fieldOfView = Fov;
            cam.aspect = (float)PanelWidth / PanelHeight;
            cam.nearClipPlane = 0.05f;
            float distance = span * 0.5f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            go.transform.position = centre + Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * distance;
            go.transform.LookAt(centre);
            var tex = RenderPanel(cam);
            Object.DestroyImmediate(go);
            return tex;
        }

        public const float FrontYaw = CameraYaw;

        Texture2D RenderPanel(Camera cam)
        {
            var rt = new RenderTexture(PanelWidth, PanelHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(PanelWidth, PanelHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, PanelWidth, PanelHeight), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            return tex;
        }

        /// <summary>Joins panels left to right, with a thin divider, into one PNG.</summary>
        public static void SaveStrip(IReadOnlyList<Texture2D> panels, string dir, string name)
        {
            Directory.CreateDirectory(dir);
            int width = panels.Count * PanelWidth + (panels.Count - 1) * DividerWidth;
            var strip = new Texture2D(width, PanelHeight, TextureFormat.RGB24, false);
            var fill = new Color32[width * PanelHeight];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(20, 20, 20, 255);
            strip.SetPixels32(fill);
            for (int i = 0; i < panels.Count; i++)
                strip.SetPixels(i * (PanelWidth + DividerWidth), 0, PanelWidth, PanelHeight, panels[i].GetPixels());
            strip.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), strip.EncodeToPNG());
            Object.DestroyImmediate(strip);
            foreach (var p in panels) Object.DestroyImmediate(p);
        }
    }
}
