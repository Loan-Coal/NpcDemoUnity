using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>Draws the text of the quest log and the confirm prompt on a plain backdrop and saves it as an image.</summary>
    public sealed class ShowcaseM4Panel
    {
        const float OrthoSize = 4.5f;
        const float CameraZ = -10f;
        const float ColumnLeft = -7.4f, ColumnRight = 0.4f, Top = 4.1f;
        const float CharSize = 0.08f;
        const int FontSize = 48;
        const float MinInkShare = 0.002f;
        static readonly Color Backdrop = new Color(0.08f, 0.09f, 0.11f);
        static readonly Color Ink = new Color(0.95f, 0.93f, 0.85f);

        readonly List<GameObject> _spawned = new List<GameObject>();

        public void Save(string heading, string questLog, string prompt, string dir, string name)
        {
            var cam = MakeCamera();
            MakeText("Heading", heading, new Vector3(ColumnLeft, Top, 0f), FontSize + 16);
            MakeText("QuestLog", "QUEST LOG\n\n" + questLog, new Vector3(ColumnLeft, Top - 1.2f, 0f), FontSize);
            MakeText("Prompt", "CONFIRM PROMPT\n\n" + prompt, new Vector3(ColumnRight, Top - 1.2f, 0f), FontSize);

            var tex = DialogueCameraRig.Capture(cam);
            var ink = CountInk(tex);
            Object.DestroyImmediate(tex);
            Assert.That(ink, Is.GreaterThan(MinInkShare), name + ": the text is drawn, the image is not blank");
            DialogueCameraRig.SaveRender(cam, dir, name);
            Clear();
        }

        public void Clear()
        {
            foreach (var go in _spawned) if (go != null) Object.DestroyImmediate(go);
            _spawned.Clear();
        }

        Camera MakeCamera()
        {
            var go = new GameObject("M4PanelCam");
            _spawned.Add(go);
            go.transform.position = new Vector3(0f, 0f, CameraZ);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = OrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
            cam.aspect = (float)DialogueCameraRig.Width / DialogueCameraRig.Height;
            return cam;
        }

        void MakeText(string name, string text, Vector3 position, int fontSize)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            go.transform.position = position;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = font;
            mesh.text = text;
            mesh.fontSize = fontSize;
            mesh.characterSize = CharSize;
            mesh.anchor = TextAnchor.UpperLeft;
            mesh.color = Ink;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        static float CountInk(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            int ink = 0;
            foreach (var p in pixels)
                if (p.r > 150 && p.g > 150 && p.b > 120) ink++;
            return (float)ink / pixels.Length;
        }
    }
}
