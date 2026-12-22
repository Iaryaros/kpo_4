using Microsoft.EntityFrameworkCore;
using OrdersService.Infrastructure;
using OrdersService.Infrastructure.Data;
using OrdersService.Presentation.Endpoints;
using OrdersService.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOpenApi("api");
builder.Services.AddInfrastructure();
builder.Services.AddUseCases();

var app = builder.Build();

// Применяем миграции до старта обработки запросов
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersServiceDbContext>();
    db.Database.Migrate();
}

app.MapGet("/health", () => Results.Ok()).ExcludeFromDescription();
app.MapOpenApi();
app.MapGet("/orders/openapi.json", () => Results.Redirect("/openapi/api.json")).ExcludeFromDescription();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(builder.Configuration["SwaggerDocument"] ?? "/openapi/api.json", "Orders API");
});

app.MapOrdersEndpoints();

app.Run();