namespace CampusMarket.Features.Common;

public static class HandlerRegistration
{
    private static readonly Type[] HandlerInterfaces =
        [typeof(ICommandHandler<>), typeof(ICommandHandler<,>), typeof(IQueryHandler<,>)];

    // Registers every non-abstract class in this assembly that implements a handler interface, as Scoped
    // (the same lifetime as the DbContext the handlers use). A new handler needs no registration code.
    public static IServiceCollection AddHandlers(this IServiceCollection services)
    {
        var handlers = typeof(HandlerRegistration).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false });

        foreach (var handler in handlers)
        {
            var implemented = handler.GetInterfaces()
                .Where(i => i.IsGenericType && HandlerInterfaces.Contains(i.GetGenericTypeDefinition()));

            foreach (var handlerInterface in implemented)
                services.AddScoped(handlerInterface, handler);
        }

        return services;
    }
}
