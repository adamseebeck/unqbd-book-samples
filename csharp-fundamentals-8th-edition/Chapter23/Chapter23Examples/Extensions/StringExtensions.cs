public static class StringExtensions
{
    public static bool IsCapitalized(this string value)
    {
        return !string.IsNullOrEmpty(value) && char.IsUpper(value[0]);
    }
}
