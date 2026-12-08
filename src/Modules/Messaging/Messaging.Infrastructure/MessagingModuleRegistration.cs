using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RentalPlatform.Messaging.Application;
using RentalPlatform.Messaging.Contracts;
using RentalPlatform.Messaging.Infrastructure.Persistence;
using RentalPlatform.SharedKernel;

namespace RentalPlatform.Messaging.Infrastructure;

public sealed class MessagingModuleDatabase(MessagingDbContext db) : IModuleDatabase
{
    public string ModuleName => "Messaging";

    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
}

public static class MessagingModuleRegistration
{
    /// <summary>Registers the module. The host must also register <see cref="IRealtimePush"/>.</summary>
    public static IServiceCollection AddMessagingModule(
        this IServiceCollection services,
        string? connectionString,
        MessagingModuleOptions options)
    {
        services.AddSingleton(options);
        services.AddDbContext<MessagingDbContext>(o =>
            o.UseNpgsql(connectionString, x => x.MigrationsHistoryTable("__EFMigrationsHistory", MessagingDbContext.Schema)));

        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IViewingRepository, ViewingRepository>();
        services.AddScoped<MessagingQueries>();
        services.AddScoped<IMessagingQueries>(sp => sp.GetRequiredService<MessagingQueries>());
        services.AddScoped<IViewingQueries>(sp => sp.GetRequiredService<MessagingQueries>());
        services.AddScoped<IModuleDatabase, MessagingModuleDatabase>();
        services.AddSingleton<IChatPhotoStorage, LocalChatPhotoStorage>();

        services.AddSingleton<InMemoryNotificationOutbox>();
        services.AddSingleton<INotificationOutbox>(sp => sp.GetRequiredService<InMemoryNotificationOutbox>());
        services.AddScoped<INotifications, NotificationService>();
        services.AddScoped<NotificationSender>();
        services.AddHttpClient(NotificationSender.LineClient, c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddHostedService<NotificationDispatcher>();

        services.AddScoped<MessagePoster>();
        services.AddScoped<StartConversationHandler>();
        services.AddScoped<SendMessageHandler>();
        services.AddScoped<MarkReadHandler>();
        services.AddScoped<SendPhotoHandler>();
        services.AddScoped<TypingHandler>();
        services.AddScoped<GetChatPhotoHandler>();
        services.AddScoped<InboxHandler>();
        services.AddScoped<MessageHistoryHandler>();
        services.AddScoped<RequestViewingHandler>();
        services.AddScoped<DecideViewingHandler>();
        services.AddScoped<MyViewingsHandler>();
        return services;
    }
}
