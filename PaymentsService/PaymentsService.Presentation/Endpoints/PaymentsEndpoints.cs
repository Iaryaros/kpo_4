using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PaymentsService.UseCases;
using PaymentsService.UseCases.Payments.CreateAccount;
using PaymentsService.UseCases.Payments.GetBalance;
using PaymentsService.UseCases.Payments.TopUp;

namespace PaymentsService.Presentation.Endpoints;

public static class PaymentsEndpoints
{
    public static WebApplication MapPaymentsEndpoints(this WebApplication app)
    {
        var payments = app.MapGroup("/payments").WithTags("Payments");

        payments.MapPost("accounts", async (CreateAccountRequestBody body, ICreateAccountRequestHandler handler, CancellationToken ct) =>
        {
            if (body.UserId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "userId is required" });
            }

            try
            {
                var response = await handler.HandleAsync(new CreateAccountRequest(body.UserId), ct);
                return Results.Ok(response);
            }
            catch (AccountAlreadyExistsException)
            {
                return Results.Conflict(new { error = "account already exists" });
            }
        }).WithName("CreateAccount").WithSummary("Create account");

        payments.MapPost("topup", async (TopUpRequestBody body, ITopUpRequestHandler handler, CancellationToken ct) =>
        {
            if (body.UserId == Guid.Empty || body.Amount <= 0)
            {
                return Results.BadRequest(new { error = "userId and positive amount are required" });
            }

            try
            {
                var response = await handler.HandleAsync(new TopUpRequest(body.UserId, body.Amount), ct);
                return Results.Ok(response);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound(new { error = "account not found" });
            }
            catch (ArgumentOutOfRangeException)
            {
                return Results.BadRequest(new { error = "amount must be positive" });
            }
        }).WithName("TopUp").WithSummary("Top up account");

        payments.MapGet("balance", async (Guid userId, IGetBalanceRequestHandler handler, CancellationToken ct) =>
        {
            if (userId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "userId query parameter is required" });
            }

            var balance = await handler.HandleAsync(new GetBalanceRequest(userId), ct);
            return balance is null
                ? Results.NotFound(new { error = "account not found" })
                : Results.Ok(balance);
        }).WithName("GetBalance").WithSummary("Get account balance");

        return app;
    }
}