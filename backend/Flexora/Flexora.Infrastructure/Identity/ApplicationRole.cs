using Microsoft.AspNetCore.Identity;

namespace Flexora.Infrastructure.Identity;

public class ApplicationRole : IdentityRole<Guid>
{
    public string? Description { get; private set; }

    public bool IsSystemRole { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public ApplicationRole()
    {
        Id = Guid.NewGuid();

        CreatedAt = DateTimeOffset.UtcNow;
    }

    public ApplicationRole(
        string name,
        string? description = null,
        bool isSystemRole = false) : this()
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Role name is required.",
                nameof(name));
        }

        name = name.Trim();

        if (name.Length > 100)
        {
            throw new ArgumentException(
                "Role name cannot exceed 100 characters.",
                nameof(name));
        }

        Name = name;

        IsSystemRole = isSystemRole;

        SetDescription(description);
    }

    public void UpdateDescription(string? description)
    {
        SetDescription(description);

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void SetDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;

            return;
        }

        description = description.Trim();

        if (description.Length > 500)
        {
            throw new ArgumentException(
                "Role description cannot exceed 500 characters.",
                nameof(description));
        }

        Description = description;
    }
}