using Microsoft.AspNetCore.Identity;

namespace Flexora.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; private set; } = string.Empty;

    public string? LastName { get; private set; }

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public string FullName =>
        string.IsNullOrWhiteSpace(LastName)
            ? FirstName
            : $"{FirstName} {LastName}";

    public ApplicationUser()
    {
        Id = Guid.NewGuid();

        SecurityStamp = Guid.NewGuid().ToString();

        IsActive = true;

        CreatedAt = DateTimeOffset.UtcNow;
    }

    public ApplicationUser(
        string firstName,
        string? lastName,
        string email) : this()
    {
        SetName(firstName, lastName);

        SetInitialEmail(email);
    }

    public void UpdateProfile(
        string firstName,
        string? lastName)
    {
        SetName(firstName, lastName);

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void RecordLogin()
    {
        if (!IsActive)
        {
            throw new InvalidOperationException(
                "Inactive users cannot log in.");
        }

        LastLoginAt = DateTimeOffset.UtcNow;
    }

    private void SetName(
        string firstName,
        string? lastName)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException(
                "First name is required.",
                nameof(firstName));
        }

        firstName = firstName.Trim();

        if (firstName.Length > 100)
        {
            throw new ArgumentException(
                "First name cannot exceed 100 characters.",
                nameof(firstName));
        }

        lastName = string.IsNullOrWhiteSpace(lastName)
            ? null
            : lastName.Trim();

        if (lastName?.Length > 100)
        {
            throw new ArgumentException(
                "Last name cannot exceed 100 characters.",
                nameof(lastName));
        }

        FirstName = firstName;

        LastName = lastName;
    }

    private void SetInitialEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException(
                "Email is required.",
                nameof(email));
        }

        email = email.Trim();

        if (email.Length > 254)
        {
            throw new ArgumentException(
                "Email cannot exceed 254 characters.",
                nameof(email));
        }

        Email = email;

        UserName = email;
    }
}