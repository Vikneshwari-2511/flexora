namespace Flexora.Application.Common.Exceptions;

public sealed class TenantAccessException : Exception
{
    public TenantAccessException()
        : base("Access to the requested tenant resource is denied.")
    {
    }

    public TenantAccessException(string message)
        : base(message)
    {
    }

    public TenantAccessException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}