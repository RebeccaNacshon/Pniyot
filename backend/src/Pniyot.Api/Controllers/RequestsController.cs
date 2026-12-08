using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pniyot.Application.Common;
using Pniyot.Application.Requests;
using Pniyot.Application.Requests.Queries;
using Pniyot.Application.Requests.StatusChanges;
using Pniyot.Application.Requests.Summary;
using Pniyot.Domain.Requests;

namespace Pniyot.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/requests")]
public sealed class RequestsController(RequestQueryService queries, StatusChangeService statusChanges) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<RequestDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<PagedResult<RequestDto>>> List([FromQuery] RequestListQuery query, CancellationToken ct) =>
        await queries.GetPageAsync(query, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<RequestDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<RequestDetailsDto>> Get(int id, CancellationToken ct) =>
        await queries.GetByIdAsync(id, ct) is { } request ? request : RequestNotFound(id);

    [HttpGet("{id:int}/history")]
    [ProducesResponseType<IReadOnlyList<StatusChangeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<StatusChangeDto>>> History(int id, CancellationToken ct) =>
        await queries.GetHistoryAsync(id, ct) is { } history ? Ok(history) : RequestNotFound(id);

    [HttpGet("summary")]
    [ProducesResponseType<RequestSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RequestSummaryDto>> Summary(CancellationToken ct) =>
        await queries.GetSummaryAsync(ct);

    [HttpGet("workflow")]
    [ProducesResponseType<Dictionary<RequestStatus, IReadOnlyList<RequestStatus>>>(StatusCodes.Status200OK)]
    public ActionResult<Dictionary<RequestStatus, IReadOnlyList<RequestStatus>>> Workflow() =>
        Enum.GetValues<RequestStatus>().ToDictionary(status => status, StatusTransitions.AllowedFrom);

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<RequestDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, "application/problem+json")]
    public async Task<ActionResult<RequestDto>> ChangeStatus(int id, ChangeStatusCommand command, CancellationToken ct)
    {
        var result = await statusChanges.ChangeStatusAsync(id, command, ct);

        return result.Outcome switch
        {
            StatusChangeOutcome.Updated => result.Request!,
            StatusChangeOutcome.NotFound => RequestNotFound(id),
            StatusChangeOutcome.Conflict => ProblemResult(
                StatusCodes.Status409Conflict, "הפנייה שונתה על ידי משתמש אחר", result.Error,
                ("currentStatus", result.Request!.Status), ("currentVersion", result.Request.Version)),
            StatusChangeOutcome.InvalidTransition => ProblemResult(
                StatusCodes.Status422UnprocessableEntity, "שינוי הסטטוס אינו מותר", result.Error,
                ("currentStatus", result.Request!.Status), ("allowedStatuses", result.AllowedStatuses)),
            _ => throw new InvalidOperationException($"Unhandled outcome {result.Outcome}."),
        };
    }

    [HttpPost("status/bulk")]
    [ProducesResponseType<BulkStatusChangeResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<BulkStatusChangeResult>> BulkChangeStatus(BulkChangeStatusCommand command, CancellationToken ct) =>
        await statusChanges.BulkChangeStatusAsync(command, ct);

    private ObjectResult RequestNotFound(int id) =>
        ProblemResult(StatusCodes.Status404NotFound, "הפנייה לא נמצאה", $"פנייה {id} לא נמצאה.");

    private ObjectResult ProblemResult(int status, string title, string? detail, params (string Key, object? Value)[] extensions)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, status, title, detail: detail);
        foreach (var (key, value) in extensions)
        {
            problem.Extensions[key] = value;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }
}
