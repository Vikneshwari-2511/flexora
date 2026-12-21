using System.Text.RegularExpressions;
using Flexora.Domain.Common;

namespace Flexora.Domain.Entities.Businesses;

public class BusinessCategory : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    private BusinessCategory()
    {
    }

    public BusinessCategory(string name, string code)
    {
        SetName(name);
        SetCode(code);

        IsActive = true;
    }

    public void UpdateName(string name)
    {
        SetName(name);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Business category name is required.",
                nameof(name));
        }

        name = name.Trim();

        if (name.Length > 100)
        {
            throw new ArgumentException(
                "Category name cannot exceed 100 characters.",
                nameof(name));
        }

        Name = name;
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException(
                "Business category code is required.",
                nameof(code));
        }

        code = code.Trim().ToUpperInvariant();

        if (code.Length > 50 ||
            !Regex.IsMatch(code, @"^[A-Z0-9]+(_[A-Z0-9]+)*$"))
        {
            throw new ArgumentException(
                "Invalid business category code.",
                nameof(code));
        }

        Code = code;
    }
}