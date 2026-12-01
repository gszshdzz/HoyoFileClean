namespace HoyoFileClean.Desktop;

internal static class DifferenceText
{
    internal static string CategoryName(DifferenceCategory category) => category switch
    {
        DifferenceCategory.GameOnly => L.Get("Desktop.Differences.Categories.GameOnly"),
        DifferenceCategory.ReferenceOnly => L.Get("Desktop.Differences.Categories.ReferenceOnly"),
        DifferenceCategory.Different => L.Get("Desktop.Differences.Categories.Different"),
        DifferenceCategory.Equal => L.Get("Desktop.Differences.Categories.Equal"),
        _ => L.Get("Desktop.Differences.Categories.OutsideScope")
    };
}
