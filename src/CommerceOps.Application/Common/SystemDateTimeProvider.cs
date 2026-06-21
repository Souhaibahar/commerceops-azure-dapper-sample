using CommerceOps.Application.Abstractions;

namespace CommerceOps.Application.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
