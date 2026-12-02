namespace GitUI.UserControls;

internal static class TreeSearch
{
    public static bool Matches(string value, string filter)
    {
        return value.Contains(filter, StringComparison.OrdinalIgnoreCase);
    }
}
