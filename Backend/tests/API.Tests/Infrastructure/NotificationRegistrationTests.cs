using Domain.Payments.Events;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace API.Tests.Infrastructure;

/// <summary>
/// Guards the composition root against registering MediatR twice. When the
/// application assembly is scanned more than once, every notification handler
/// is invoked more than once, so a single payment domain event would try to pay
/// the same invoice twice.
/// </summary>
public class NotificationRegistrationTests
{
    private static IServiceCollection BuildApplicationServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication(new ConfigurationBuilder().Build());
        return services;
    }

    [Fact]
    public void AddApplication_Should_RegisterEachNotificationHandlerOnce()
    {
        var services = BuildApplicationServices();

        var duplicates = services
            .Where(d => d.ServiceType.IsGenericType
                && d.ServiceType.GetGenericTypeDefinition() == typeof(INotificationHandler<>))
            .GroupBy(d => (d.ServiceType, d.ImplementationType))
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        duplicates.Should().BeEmpty();
    }

    [Fact]
    public void PaymentProcessedEvent_Should_HaveExactlyOneHandler()
    {
        var services = BuildApplicationServices();

        services
            .Count(d => d.ServiceType == typeof(INotificationHandler<PaymentProcessedEvent>))
            .Should().Be(1);
    }
}
