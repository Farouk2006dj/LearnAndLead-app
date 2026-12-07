using System.Globalization;

namespace LearnAndLeadBackend.BLL.Extensions
{
    public static class StringExtensions
    {
        public static string ToTitleCase(this string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return string.Empty;

            return CultureInfo.InvariantCulture.TextInfo
                .ToTitleCase(name.Trim().ToLowerInvariant());
        }
    }
}
