using OnlineStore.Api.Contracts;
using OnlineStore.Api.Services;
using OnlineStore.Domain;

namespace OnlineStore.Api.Endpoints;

public static class ReturnEndpoints
{
    public static void MapReturnEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/returns");

        group.MapGet("/", async (string? status, ReturnApplicationService service, CancellationToken ct) =>
        {
            ReturnStatus? parsedStatus = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse<ReturnStatus>(status, ignoreCase: true, out var statusVal))
                {
                    return Results.BadRequest(new
                    {
                        error = $"Invalid return status '{status}'. Allowed values: {string.Join(", ", Enum.GetNames<ReturnStatus>())}."
                    });
                }
                parsedStatus = statusVal;
            }

            var items = await service.GetAllAsync(parsedStatus, ct);
            return Results.Ok(items.Select(ReturnRequestResponse.FromDomain).ToList());
        });

        group.MapGet("/{id:guid}", async (Guid id, ReturnApplicationService service, CancellationToken ct) =>
        {
            try
            {
                var result = await service.GetByIdAsync(id, ct);
                return Results.Ok(ReturnRequestResponse.FromDomain(result));
            }
            catch (EntityNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        });

        group.MapPost("/", async (CreateReturnRequestDto? dto, ReturnApplicationService service, CancellationToken ct) =>
        {
            if (dto is null)
                return Results.BadRequest(new { error = "Request body is required." });

            try
            {
                var created = await service.CreateAsync(dto, ct);
                return Results.Created($"/returns/{created.Id}", ReturnRequestResponse.FromDomain(created));
            }
            catch (EntityNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReturnConflictException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or DomainRuleViolationException)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapPost("/{id:guid}/items", async (Guid id, AddReturnItemRequestDto? dto, ReturnApplicationService service, CancellationToken ct) =>
        {
            if (dto is null)
                return Results.BadRequest(new { error = "Request body is required." });

            try
            {
                var updated = await service.AddItemAsync(id, dto, ct);
                return Results.Ok(ReturnRequestResponse.FromDomain(updated));
            }
            catch (EntityNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReturnConflictException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException or DomainRuleViolationException)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapPost("/{id:guid}/approve", async (Guid id, ResolveReturnRequestDto? dto, ReturnApplicationService service, CancellationToken ct) =>
        {
            try
            {
                var approved = await service.ApproveAsync(id, dto?.Note, ct);
                return Results.Ok(ReturnRequestResponse.FromDomain(approved));
            }
            catch (EntityNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReturnConflictException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (DomainRuleViolationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapPost("/{id:guid}/reject", async (Guid id, ResolveReturnRequestDto? dto, ReturnApplicationService service, CancellationToken ct) =>
        {
            try
            {
                var rejected = await service.RejectAsync(id, dto?.Note, ct);
                return Results.Ok(ReturnRequestResponse.FromDomain(rejected));
            }
            catch (EntityNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (ReturnConflictException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
        });
    }
}
