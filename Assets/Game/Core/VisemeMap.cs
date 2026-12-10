namespace NpcDemo.Game
{
    /// <summary>Maps text characters to Meta viseme blendshape names. Pure, case-insensitive.</summary>
    public static class VisemeMap
    {
        public const string Silence = "viseme_sil";

        public static string For(char c) => char.ToLowerInvariant(c) switch
        {
            'a' => "viseme_aa",
            'e' => "viseme_E",
            'i' or 'y' => "viseme_I",
            'o' => "viseme_O",
            'u' or 'w' => "viseme_U",
            'p' or 'b' or 'm' => "viseme_PP",
            'f' or 'v' => "viseme_FF",
            't' or 'd' => "viseme_DD",
            'k' or 'g' or 'c' or 'q' => "viseme_kk",
            'j' => "viseme_CH",
            's' or 'z' or 'x' => "viseme_SS",
            'n' or 'l' => "viseme_nn",
            'r' => "viseme_RR",
            'h' => "viseme_TH",
            _ => Silence,
        };

        /// <summary>Viseme of character floor(seconds * charsPerSecond); silence outside the text.</summary>
        public static string AtTime(string text, float seconds, float charsPerSecond)
        {
            int index = (int)System.Math.Floor(seconds * charsPerSecond);
            return index < 0 || index >= text.Length ? Silence : For(text[index]);
        }
    }
}
