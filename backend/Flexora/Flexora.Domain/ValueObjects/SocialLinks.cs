namespace Flexora.Domain.ValueObjects;

public sealed record SocialLinks
{
    public string? Instagram { get; private init; }

    public string? Facebook { get; private init; }

    public string? YouTube { get; private init; }

    public string? LinkedIn { get; private init; }

    public string? Website { get; private init; }

    public SocialLinks(
        string? instagram = null,
        string? facebook = null,
        string? youTube = null,
        string? linkedIn = null,
        string? website = null)
    {
        Instagram = ValidateUrl(instagram);
        Facebook = ValidateUrl(facebook);
        YouTube = ValidateUrl(youTube);
        LinkedIn = ValidateUrl(linkedIn);
        Website = ValidateUrl(website);
    }

    private static string? ValidateUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        url = url.Trim();

        if (url.Length > 2048 ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new ArgumentException(
                "A valid HTTPS URL is required.",
                nameof(url));
        }

        return uri.AbsoluteUri;
    }
}