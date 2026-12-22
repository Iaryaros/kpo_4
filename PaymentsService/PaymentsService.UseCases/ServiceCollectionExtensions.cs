using Microsoft.Extensions.DependencyInjection;
using PaymentsService.UseCases.Payments.CreateAccount;
using PaymentsService.UseCases.Payments.GetBalance;
using PaymentsService.UseCases.Payments.ProcessOrderCreated;
using PaymentsService.UseCases.Payments.ProcessOutbox;
using PaymentsService.UseCases.Payments.PublishPaymentResult;
using PaymentsService.UseCases.Payments.TopUp;

namespace PaymentsService.UseCases;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ICreateAccountRequestHandler, CreateAccountRequestHandler>();
        services.AddScoped<ITopUpRequestHandler, TopUpRequestHandler>();
        services.AddScoped<IGetBalanceRequestHandler, GetBalanceRequestHandler>();
        services.AddScoped<IProcessOrderCreatedRequestHandler, ProcessOrderCreatedRequestHandler>();
        services.AddScoped<IOutboxProcessor, ProcessOutboxRequestHandler>();
        return services;
    }
}