using BookingService.Infrastructure.Data;
using BookingService.Infrastructure.Messaging;
using BookingService.Infrastructure.Messaging.Contracts;

namespace BookingService.Services;

public class StuckCancellationsJob : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    
    public StuckCancellationsJob(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        
        using var scope = _serviceProvider.CreateScope();
        
        var repository = scope.ServiceProvider.GetRequiredService<BookingRepository>();
        var eventPublisher = scope.ServiceProvider.GetRequiredService<BookingEventPublisher>();

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var currentTime = DateTimeOffset.Now;
            var stuckJobs = await repository.FindStuckCancellationsAsync(currentTime);

            foreach (var stuckJob in stuckJobs)
            {
                await eventPublisher.PublishCancelBookingJob(new CancelBookingJobByRequestIdRequest()
                {
                    EventId = new Guid(),
                    RequestId = stuckJob.CatalogRequestId!.Value
                });
            }
        }
    }
}