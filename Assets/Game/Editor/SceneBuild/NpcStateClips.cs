using NpcDemo.Presentation;

namespace NpcDemo.Editor.SceneBuild
{
    /// <summary>One animator state and the library clip that plays in it.</summary>
    public readonly struct NpcStateClip
    {
        public readonly NpcBodyState State;
        public readonly string Library;
        public readonly string Clip;

        public NpcStateClip(NpcBodyState state, string library, string clip)
        {
            State = state; Library = library; Clip = clip;
        }

        /// <summary>The name the clip has once imported (the FBX take is named "Armature|&lt;clip&gt;").</summary>
        public string ImportedName => ClipPrefix + Clip;

        public const string ClipPrefix = "Armature|";
    }

    /// <summary>
    /// Which Quaternius Universal Animation Library clip (CC0, D-009) plays in each NPC state.
    /// Idle, Walk and Talk have an exact clip. The libraries have no thinking loop, so Think is the calmest standing
    /// one: UAL2's Idle_No_Loop, arms down with the head bowed and turning slowly, which differs from Idle and Talk.
    /// (The folded-arms idle was tried first and pressed both hands into the hoodie on this body.)
    /// </summary>
    public static class NpcStateClips
    {
        public const string Library1 = "Assets/Art/Animation/UAL1_Standard.fbx";
        public const string Library2 = "Assets/Art/Animation/UAL2_Standard.fbx";

        public const string IdleClip = "Idle_Loop";
        public const string WalkClip = "Walk_Loop";
        public const string TalkClip = "Idle_Talking_Loop";
        public const string ThinkClip = "Idle_No_Loop";

        public static readonly NpcStateClip[] All =
        {
            new NpcStateClip(NpcBodyState.Idle, Library1, IdleClip),
            new NpcStateClip(NpcBodyState.Walk, Library1, WalkClip),
            new NpcStateClip(NpcBodyState.Talk, Library1, TalkClip),
            new NpcStateClip(NpcBodyState.Think, Library2, ThinkClip),
        };
    }
}
