using Microsoft.Extensions.DependencyInjection;
using OrdersService.UseCases.Orders.CreateOrder;
using OrdersService.UseCases.Orders.GetOrder;
using OrdersService.UseCases.Orders.ListOrders;
using OrdersService.UseCases.Orders.ProcessOutbox;
using OrdersService.UseCases.Orders.UpdateOrderStatus;

namespace OrdersService.UseCases;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<ICreateOrderRequestHandler, CreateOrderRequestHandler>();
        services.AddScoped<IListOrdersRequestHandler, ListOrdersRequestHandler>();
        services.AddScoped<IGetOrderRequestHandler, GetOrderRequestHandler>();
        services.AddScoped<IUpdateOrderStatusRequestHandler, UpdateOrderStatusRequestHandler>();
        services.AddScoped<IOutboxProcessor, ProcessOutboxRequestHandler>();
        return services;
    }
}