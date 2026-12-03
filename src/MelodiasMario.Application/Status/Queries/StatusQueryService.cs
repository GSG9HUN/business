using MelodiasMario.Application.Status.Models;
using MelodiasMario.Interface.Service.Persistence.Status;

namespace MelodiasMario.Application.Status.Queries;

/// <summary>Checks database health while preserving cancellation and diagnostic failures.</summary>
public sealed class StatusQueryService(IDbStatusCheck statusCheckRepository)
{
    /// <summary>Reports connection failures without translating caller cancellation into unavailability.</summary>
    public async Task<DatabaseStatus> GetDatabaseStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            var isAvailable = await statusCheckRepository.CanConnectAsync(cancellationToken);
            return new DatabaseStatus(isAvailable, isAvailable ? null : "Database connection failed.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new DatabaseStatus(false, exception.Message);
        }
    }
}
