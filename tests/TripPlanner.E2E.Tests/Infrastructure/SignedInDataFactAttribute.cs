using Xunit.Abstractions;
using Xunit.Sdk;

namespace TripPlanner.E2E.Tests.Infrastructure;

/// <summary>Thrown inside a <see cref="SignedInDataFactAttribute"/> test to report it as skipped, with a stated reason.</summary>
public sealed class DataUnavailableException(string reason) : Exception(reason);

/// <summary>
/// A signed-in fact that needs data the shared fixture trip does not hold. It skips at discovery without a signed-in
/// session, and skips at run time (rather than failing) when a test throws <see cref="DataUnavailableException"/>.
/// </summary>
[XunitTestCaseDiscoverer("TripPlanner.E2E.Tests.Infrastructure.SignedInDataFactDiscoverer", "TripPlanner.E2E.Tests")]
public sealed class SignedInDataFactAttribute : FactAttribute
{
    public SignedInDataFactAttribute()
    {
        if (!E2EEnvironment.HasSignedInSession)
        {
            Skip = E2EEnvironment.SignedInSkipReason;
        }
    }
}

public sealed class SignedInDataFactDiscoverer(IMessageSink diagnosticMessageSink) : FactDiscoverer(diagnosticMessageSink)
{
    protected override IXunitTestCase CreateTestCase(ITestFrameworkDiscoveryOptions discoveryOptions, ITestMethod testMethod, IAttributeInfo factAttribute)
        => new SignedInDataTestCase(DiagnosticMessageSink, discoveryOptions.MethodDisplayOrDefault(), discoveryOptions.MethodDisplayOptionsOrDefault(), testMethod);
}

public sealed class SignedInDataTestCase : XunitTestCase
{
    [Obsolete("Called by the de-serializer; should only be called by deriving classes for de-serialization purposes", error: true)]
    public SignedInDataTestCase()
    {
    }

    public SignedInDataTestCase(IMessageSink diagnosticMessageSink, TestMethodDisplay defaultMethodDisplay, TestMethodDisplayOptions defaultMethodDisplayOptions, ITestMethod testMethod)
        : base(diagnosticMessageSink, defaultMethodDisplay, defaultMethodDisplayOptions, testMethod)
    {
    }

    public override async Task<RunSummary> RunAsync(IMessageSink diagnosticMessageSink, IMessageBus messageBus, object[] constructorArguments, ExceptionAggregator aggregator, CancellationTokenSource cancellationTokenSource)
    {
        var bus = new SkipAwareMessageBus(messageBus);
        var summary = await base.RunAsync(diagnosticMessageSink, bus, constructorArguments, aggregator, cancellationTokenSource);
        if (bus.SkippedCount > 0)
        {
            summary.Failed -= bus.SkippedCount;
            summary.Skipped += bus.SkippedCount;
        }

        return summary;
    }

    private sealed class SkipAwareMessageBus(IMessageBus inner) : IMessageBus
    {
        public int SkippedCount { get; private set; }

        public bool QueueMessage(IMessageSinkMessage message)
        {
            if (message is ITestFailed failed && failed.ExceptionTypes.FirstOrDefault() == typeof(DataUnavailableException).FullName)
            {
                SkippedCount++;
                return inner.QueueMessage(new TestSkipped(failed.Test, failed.Messages.FirstOrDefault()));
            }

            return inner.QueueMessage(message);
        }

        public void Dispose()
        {
        }
    }
}
