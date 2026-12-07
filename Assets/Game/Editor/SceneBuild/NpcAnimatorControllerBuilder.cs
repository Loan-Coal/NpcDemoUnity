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

        [MenuItem("NpcDemo/Build/NPC Animator Controller")]
        public static void Build()
        {
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("State", AnimatorControllerParameterType.Int);

            var layer = controller.layers[0];
            layer.iKPass = true;

            var sm = layer.stateMachine;
            var idle  = AddState(sm, "Idle",  new Vector3(250f,   0f));
            var walk  = AddState(sm, "Walk",  new Vector3(250f,  60f));
            var talk  = AddState(sm, "Talk",  new Vector3(250f, 120f));
            var think = AddState(sm, "Think", new Vector3(250f, 180f));

            sm.defaultState = idle;

            AddAnyTransition(sm, idle,  0);
            AddAnyTransition(sm, walk,  1);
            AddAnyTransition(sm, talk,  2);
            AddAnyTransition(sm, think, 3);

            var layers = controller.layers;
            layers[0] = layer;
            controller.layers = layers;

            AssetDatabase.SaveAssets();
            Debug.Log($"[NpcAnimatorControllerBuilder] wrote {ControllerPath}");
        }

        static AnimatorState AddState(AnimatorStateMachine sm, string name, Vector3 pos) =>
            sm.AddState(name, pos);

        static void AddAnyTransition(AnimatorStateMachine sm, AnimatorState dest, int stateValue)
        {
            var t = sm.AddAnyStateTransition(dest);
            t.hasExitTime        = false;
            t.duration           = 0f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.Equals, stateValue, "State");
        }
    }
}
