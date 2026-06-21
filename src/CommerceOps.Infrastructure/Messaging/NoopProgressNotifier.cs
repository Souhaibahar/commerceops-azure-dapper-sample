using CommerceOps.Application.Abstractions;

namespace CommerceOps.Infrastructure.Messaging;

public sealed class NoopProgressNotifier : IProgressNotifier
{
    public Task NotifyImportProgressAsync(
        ImportProgressUpdate update,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
