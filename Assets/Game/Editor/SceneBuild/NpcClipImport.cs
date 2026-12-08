using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Sets the import settings the NPC states need on the animation libraries: the used clips loop, and their root
    /// (rotation, height, XZ) is baked into the pose so a body never drifts or turns away from where the game put it.
    /// Every other clip keeps its default settings, so other users of the libraries are unaffected.
    /// </summary>
    public static class NpcClipImport
    {
        /// <summary>Applies the settings to the named clips of one FBX; returns false when nothing needed changing.</summary>
        public static bool Apply(string fbxPath, ICollection<string> importedClipNames)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) throw new System.InvalidOperationException($"No model importer for {fbxPath}.");

            var current = importer.clipAnimations;
            var clips = (current.Length > 0 ? current : importer.defaultClipAnimations).ToArray();
            bool changed = current.Length == 0;
            foreach (var name in importedClipNames)
                if (clips.All(c => c.name != name))
                    throw new System.InvalidOperationException(
                        $"{fbxPath} has no clip '{name}'. It has: {string.Join(", ", clips.Select(c => c.name))}.");

            for (int i = 0; i < clips.Length; i++)
            {
                if (!importedClipNames.Contains(clips[i].name)) continue;
                changed |= SetBaked(ref clips[i]);
            }
            if (!changed) return false;

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return true;
        }

        static bool SetBaked(ref ModelImporterClipAnimation c)
        {
            bool already = c.loopTime && c.lockRootRotation && c.lockRootHeightY && c.lockRootPositionXZ
                           && c.keepOriginalOrientation && c.keepOriginalPositionY && c.keepOriginalPositionXZ;
            c.loopTime = true;
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
            return !already;
        }
    }
}
