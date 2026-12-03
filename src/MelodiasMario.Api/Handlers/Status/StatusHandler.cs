using API.Errors;
using API.Mapping;
using API.Results;
using MelodiasMario.Application.Status.Queries;

namespace API.Handlers.Status;

/// <summary>Maps database health to the existing HTTP result envelope.</summary>
public static class StatusHandler
{
    private const int HealthyStatusValue = 200;

    /// <summary>Maps a cancelled or completed health check without changing diagnostic errors.</summary>
    public static async Task<IResult> ExecuteAsync(StatusQueryService statusQueryService, CancellationToken cancellationToken)
    {
        var status = await statusQueryService.GetDatabaseStatusAsync(cancellationToken);
        var result = status.IsAvailable
            ? ApiResult<object>.Ok(HealthyStatusValue)
            : ApiResult<object>.Fail(ApiErrorCode.DbUnavailable, status.ErrorMessage!);
        return DomainToHttpMapper.ToHttpResult(result);
    }
}
