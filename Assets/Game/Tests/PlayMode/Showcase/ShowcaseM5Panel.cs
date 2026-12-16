using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NpcDemo.Tests.PlayMode.Showcase
{
    /// <summary>Draws the text of the rumor journal on a plain backdrop and saves it as an image.</summary>
    public sealed class ShowcaseM5Panel
    {
        const float OrthoSize = 4.5f;
        const float CameraZ = -10f;
        const float Left = -7.6f, Top = 4.1f;
        const float CharSize = 0.07f;
        const int FontSize = 48;
        const int WrapWidth = 70;
        const float MinInkShare = 0.002f;
        static readonly Color Backdrop = new Color(0.08f, 0.09f, 0.11f);
        static readonly Color Ink = new Color(0.95f, 0.93f, 0.85f);

        readonly List<GameObject> _spawned = new List<GameObject>();

        public void Save(string heading, string journalText, string dir, string name)
        {
            var cam = MakeCamera();
            MakeText("Heading", heading, new Vector3(Left, Top, 0f), FontSize + 16);
            MakeText("Journal", "RUMOR JOURNAL\n\n" + Wrap(journalText), new Vector3(Left, Top - 1.2f, 0f), FontSize);

            var tex = DialogueCameraRig.Capture(cam);
            var pixels = tex.GetPixels32();
            int ink = 0;
            foreach (var p in pixels) if (p.r > 150 && p.g > 150 && p.b > 120) ink++;
            Object.DestroyImmediate(tex);
            Assert.That((float)ink / pixels.Length, Is.GreaterThan(MinInkShare), name + ": the text is drawn, the image is not blank");
            DialogueCameraRig.SaveRender(cam, dir, name);
            Clear();
        }

        public void Clear()
        {
            foreach (var go in _spawned) if (go != null) Object.DestroyImmediate(go);
            _spawned.Clear();
        }

        static string Wrap(string text)
        {
            var sb = new StringBuilder();
            foreach (var line in text.Split('\n'))
            {
                var rest = line.TrimEnd('\r');
                while (rest.Length > WrapWidth)
                {
                    int cut = rest.LastIndexOf(' ', WrapWidth);
                    if (cut <= 0) cut = WrapWidth;
                    sb.AppendLine(rest.Substring(0, cut));
                    rest = "    " + rest.Substring(cut).TrimStart();
                }
                sb.AppendLine(rest);
            }
            return sb.ToString();
        }

        Camera MakeCamera()
        {
            var go = new GameObject("M5PanelCam");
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
    }
}
