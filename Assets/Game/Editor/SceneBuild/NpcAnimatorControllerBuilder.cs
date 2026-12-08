using System.Collections.Generic;
using System.Linq;
using NpcDemo.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>
    /// Generates <c>Assets/Game/Presentation/Resources/NpcAnimatorController.controller</c>.
    /// The asset is produced from code; never hand-edit it.  Run via
    /// <c>NpcDemo/Build/NPC Animator Controller</c> or <see cref="Build"/> from the gate.
    /// </summary>
    public static class NpcAnimatorControllerBuilder
    {
        public const string ControllerPath =
            "Assets/Game/Presentation/Resources/NpcAnimatorController.controller";

        /// <summary>Seconds a state blends into the next, so a change of state does not pop.</summary>
        public const float BlendSeconds = 0.2f;

        [MenuItem("NpcDemo/Build/NPC Animator Controller")]
        public static void Build()
        {
            var clips = ImportClips();

            // Reuse the asset when it exists so its GUID, and every reference to it, survives a rebuild.
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                             ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            Clear(controller);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);

            var layer = controller.layers[0];
            layer.iKPass = true;

            var sm = layer.stateMachine;
            float y = 0f;
            foreach (var entry in NpcStateClips.All)
            {
                var state = sm.AddState(entry.State.ToString(), new Vector3(250f, y));
                state.motion = clips[entry.State];
                if (entry.State == NpcBodyState.Idle) sm.defaultState = state;
                AddAnyTransition(sm, state, (int)entry.State);
                y += 60f;
            }

            var layers = controller.layers;
            layers[0] = layer;
            controller.layers = layers;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[NpcAnimatorControllerBuilder] wrote {ControllerPath}");
        }

        /// <summary>Sets the loop and root import settings of the used clips and loads them; throws on a missing clip.</summary>
        static Dictionary<NpcBodyState, AnimationClip> ImportClips()
        {
            foreach (var library in NpcStateClips.All.GroupBy(e => e.Library))
                NpcClipImport.Apply(library.Key, library.Select(e => e.ImportedName).ToList());

            var result = new Dictionary<NpcBodyState, AnimationClip>();
            foreach (var entry in NpcStateClips.All)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(entry.Library).OfType<AnimationClip>()
                    .FirstOrDefault(c => c.name == entry.ImportedName);
                if (clip == null)
                    throw new System.InvalidOperationException(
                        $"NPC state {entry.State} needs clip '{entry.ImportedName}' in {entry.Library}, which is not there.");
                result[entry.State] = clip;
            }
            return result;
        }

        static void Clear(AnimatorController controller)
        {
            foreach (var p in controller.parameters.ToList()) controller.RemoveParameter(p);
            var sm = controller.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions.ToList()) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states.ToList()) sm.RemoveState(s.state);
        }

        static void AddAnyTransition(AnimatorStateMachine sm, AnimatorState dest, int stateValue)
        {
            var t = sm.AddAnyStateTransition(dest);
            t.hasExitTime        = false;
            t.hasFixedDuration   = true;
            t.duration           = BlendSeconds;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, stateValue, "State");
        }
    }
}
