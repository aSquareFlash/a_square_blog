namespace SquareBlog.Api.Models;

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Editor = "Editor";
    public const string Viewer = "Viewer";

    public static readonly string[] All = [Admin, Editor, Viewer];
    public static readonly string[] Writers = [Admin, Editor];

    public static string Normalize(string? role)
    {
        return All.FirstOrDefault(item =>
            string.Equals(item, role?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Viewer;
    }

    public static bool CanWrite(string? role)
    {
        return Writers.Any(item => string.Equals(item, role, StringComparison.OrdinalIgnoreCase));
    }

    public static bool CanModerate(string? role)
    {
        return string.Equals(Admin, role, StringComparison.OrdinalIgnoreCase);
    }
}
