using Microsoft.EntityFrameworkCore;
using PaymentsService.Infrastructure;
using PaymentsService.Infrastructure.Data;
using PaymentsService.Presentation.Endpoints;
using PaymentsService.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi("api");
builder.Services.AddInfrastructure();
builder.Services.AddUseCases();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentsServiceDbContext>();
    db.Database.Migrate();
}

app.MapGet("/health", () => Results.Ok()).ExcludeFromDescription();
app.MapOpenApi();
app.MapGet("/payments/openapi.json", () => Results.Redirect("/openapi/api.json")).ExcludeFromDescription();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(builder.Configuration["SwaggerDocument"] ?? "/openapi/api.json", "Payments API");
});

app.MapPaymentsEndpoints();

app.Run();