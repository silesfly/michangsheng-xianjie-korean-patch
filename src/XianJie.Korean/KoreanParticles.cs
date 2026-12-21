namespace XianJie.Korean
{
    // Minimal Korean particle handling for display slots. Korean syllables carry
    // a final consonant when (code - AC00) % 28 != 0; digits follow their Korean
    // readings for the common 0-9 particles.
    internal static class KoreanParticles
    {
        internal static bool HasFinalConsonant(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            char c = value[value.Length - 1];
            if (c >= '\uAC00' && c <= '\uD7A3') return (c - '\uAC00') % 28 != 0;
            if (c >= '0' && c <= '9') return "013678".IndexOf(c) >= 0;
            return false;
        }

        internal static string With(string word, string afterConsonant, string afterVowel) =>
            word + (HasFinalConsonant(word) ? afterConsonant : afterVowel);

        internal static string AttackPrefix(string attacker, string defender) =>
            With(attacker, "이", "가") + " " + With(defender, "을", "를") + " 공격, ";
    }
}
