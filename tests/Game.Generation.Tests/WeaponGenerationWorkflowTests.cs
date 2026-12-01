using StickCardRoguelike.Content;
using StickCardRoguelike.Generation;
using Xunit;

namespace Game.Generation.Tests;

public sealed class WeaponGenerationWorkflowTests
{
    [Fact]
    public async Task EnqueueAndProcess_CompletesThroughAllPersistedStages()
    {
        var context = new TestContext();

        WeaponGenerationJob queued = await context.Workflow.EnqueueAsync(CreateRequest());
        bool processed = await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob completed = context.Store.Required(queued.Id);

        Assert.True(processed);
        Assert.Equal(WeaponGenerationJobStatus.Completed, completed.Status);
        Assert.Equal("weapons/weapon-request-001/manifest.json", completed.AssetReference);
        Assert.Equal(5, completed.Revision);
        Assert.Equal(
            new[]
            {
                WeaponGenerationJobStatus.Queued,
                WeaponGenerationJobStatus.Moderating,
                WeaponGenerationJobStatus.CheckingBudget,
                WeaponGenerationJobStatus.Generating,
                WeaponGenerationJobStatus.Validating,
                WeaponGenerationJobStatus.Completed
            },
            context.Store.History.Select(job => job.Status));
        Assert.Equal(1, context.Provider.CallCount);
        Assert.Equal(1, context.AssetStore.CallCount);
    }

    [Fact]
    public async Task ProcessNext_EmptyQueueDoesNoWork()
    {
        var context = new TestContext();

        Assert.False(await context.Workflow.ProcessNextAsync());
        Assert.Equal(0, context.Provider.CallCount);
    }

    [Fact]
    public async Task ModerationRejection_NeverReservesBudgetOrCallsProvider()
    {
        var context = new TestContext
        {
            ModeratorDecision = WeaponGenerationDecision.Reject("Theme rejected.")
        };

        await context.Workflow.EnqueueAsync(CreateRequest());
        await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob job = context.Store.Required("weapon-request-001");

        Assert.Equal(WeaponGenerationJobStatus.Rejected, job.Status);
        Assert.Equal(WeaponGenerationFailureCode.ModerationRejected, job.FailureCode);
        Assert.Equal(0, context.Budget.CallCount);
        Assert.Equal(0, context.Provider.CallCount);
    }

    [Fact]
    public async Task BudgetRejection_NeverCallsProvider()
    {
        var context = new TestContext
        {
            BudgetDecision = WeaponGenerationDecision.Reject("Daily limit reached.")
        };

        await context.Workflow.EnqueueAsync(CreateRequest());
        await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob job = context.Store.Required("weapon-request-001");

        Assert.Equal(WeaponGenerationJobStatus.Rejected, job.Status);
        Assert.Equal(WeaponGenerationFailureCode.BudgetExceeded, job.FailureCode);
        Assert.Equal(0, context.Provider.CallCount);
    }

    [Fact]
    public async Task InvalidProviderOutput_IsNotStored()
    {
        var context = new TestContext
        {
            ValidationDecision = WeaponGenerationDecision.Reject("Image has no transparency.")
        };

        await context.Workflow.EnqueueAsync(CreateRequest());
        await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob job = context.Store.Required("weapon-request-001");

        Assert.Equal(WeaponGenerationJobStatus.Failed, job.Status);
        Assert.Equal(WeaponGenerationFailureCode.InvalidOutput, job.FailureCode);
        Assert.Equal(0, context.AssetStore.CallCount);
    }

    [Fact]
    public async Task ProviderFailure_UsesStableFailureCodeWithoutLeakingExceptionText()
    {
        var context = new TestContext();
        context.Provider.Exception = new InvalidOperationException("secret provider details");

        await context.Workflow.EnqueueAsync(CreateRequest());
        await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob job = context.Store.Required("weapon-request-001");

        Assert.Equal(WeaponGenerationFailureCode.ProviderFailure, job.FailureCode);
        Assert.DoesNotContain("secret", job.Diagnostic, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProviderTimeout_IsPersistedAsTerminalFailure()
    {
        var context = new TestContext(providerTimeout: TimeSpan.FromMilliseconds(20));
        context.Provider.WaitForCancellation = true;

        await context.Workflow.EnqueueAsync(CreateRequest());
        await context.Workflow.ProcessNextAsync();
        WeaponGenerationJob job = context.Store.Required("weapon-request-001");

        Assert.Equal(WeaponGenerationJobStatus.Failed, job.Status);
        Assert.Equal(WeaponGenerationFailureCode.ProviderTimeout, job.FailureCode);
    }

    [Fact]
    public async Task DuplicateRequestId_IsRejectedBeforeQueueingTwice()
    {
        var context = new TestContext();
        WeaponGenerationRequest request = CreateRequest();

        await context.Workflow.EnqueueAsync(request);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            context.Workflow.EnqueueAsync(request));
        Assert.Single(context.Store.QueuedIds);
    }

    [Fact]
    public void JobRejectsOutOfOrderTransitions()
    {
        WeaponGenerationJob job = WeaponGenerationJob.Queue(CreateRequest());

        Assert.Throws<InvalidOperationException>(() => job.BeginGeneration());
        Assert.Throws<InvalidOperationException>(() => job.Complete("asset"));
    }

    [Fact]
    public void BoundaryValuesRejectOversizedExternalData()
    {
        Assert.Throws<ArgumentException>(() => WeaponGenerationDecision.Reject(
            new string('x', WeaponGenerationDecision.MaximumDiagnosticLength + 1)));
        Assert.Throws<ArgumentException>(() => new GeneratedWeaponImage(
            new byte[GeneratedWeaponImage.MaximumImageBytes + 1],
            "provider",
            "model",
            "request"));
        Assert.Throws<InvalidOperationException>(() => WeaponGenerationJob
            .Queue(CreateRequest())
            .Fail((WeaponGenerationFailureCode)999, "Unknown failure."));
    }

    private static WeaponGenerationRequest CreateRequest()
    {
        return new WeaponGenerationRequest(
            "weapon-request-001",
            WeaponClassCatalog.BuiltIn.GetRequired(WeaponClassIds.OneHandedSword),
            "Solar knight",
            "Polished steel and amber",
            WeaponVisualRarity.Rare,
            new[] { "#F5F2DC", "#F2B84B", "#334455" },
            new WeaponCanvas(512, 1024),
            new NormalizedArea(0.08d, 0.03d, 0.84d, 0.94d),
            new NormalizedArea(0.42d, 0.03d, 0.16d, 0.1d),
            WeaponOutlineStyle.Clean,
            WeaponLightDirection.UpperLeft,
            42);
    }

    private sealed class TestContext
    {
        public TestContext(TimeSpan? providerTimeout = null)
        {
            Store = new FakeJobStore();
            Moderator = new FakeModerator(() => ModeratorDecision);
            Budget = new FakeBudget(() => BudgetDecision);
            Provider = new FakeProvider();
            Validator = new FakeValidator(() => ValidationDecision);
            AssetStore = new FakeAssetStore();
            Workflow = new WeaponGenerationWorkflow(
                Store,
                Moderator,
                Budget,
                Provider,
                Validator,
                AssetStore,
                providerTimeout ?? TimeSpan.FromSeconds(2));
        }

        public WeaponGenerationDecision ModeratorDecision { get; set; } =
            WeaponGenerationDecision.Allow();
        public WeaponGenerationDecision BudgetDecision { get; set; } =
            WeaponGenerationDecision.Allow();
        public WeaponGenerationDecision ValidationDecision { get; set; } =
            WeaponGenerationDecision.Allow();
        public FakeJobStore Store { get; }
        public FakeModerator Moderator { get; }
        public FakeBudget Budget { get; }
        public FakeProvider Provider { get; }
        public FakeValidator Validator { get; }
        public FakeAssetStore AssetStore { get; }
        public WeaponGenerationWorkflow Workflow { get; }
    }

    private sealed class FakeJobStore : IWeaponGenerationJobStore
    {
        private readonly Dictionary<string, WeaponGenerationJob> jobs = new(StringComparer.Ordinal);
        private readonly Queue<string> queue = new();

        public List<WeaponGenerationJob> History { get; } = new();
        public IReadOnlyCollection<string> QueuedIds => queue.ToArray();

        public Task<WeaponGenerationJob?> FindAsync(
            string jobId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            jobs.TryGetValue(jobId, out WeaponGenerationJob? job);
            return Task.FromResult(job);
        }

        public Task AddQueuedAsync(
            WeaponGenerationJob job,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!jobs.TryAdd(job.Id, job))
            {
                throw new InvalidOperationException("Duplicate job.");
            }

            queue.Enqueue(job.Id);
            History.Add(job);
            return Task.CompletedTask;
        }

        public Task<WeaponGenerationJob?> ClaimNextQueuedAsync(
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (queue.Count == 0)
            {
                return Task.FromResult<WeaponGenerationJob?>(null);
            }

            return Task.FromResult<WeaponGenerationJob?>(jobs[queue.Dequeue()]);
        }

        public Task SaveAsync(
            WeaponGenerationJob job,
            int expectedRevision,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            WeaponGenerationJob current = Required(job.Id);
            if (current.Revision != expectedRevision)
            {
                throw new InvalidOperationException("Revision conflict.");
            }

            jobs[job.Id] = job;
            History.Add(job);
            return Task.CompletedTask;
        }

        public WeaponGenerationJob Required(string id)
        {
            return jobs.TryGetValue(id, out WeaponGenerationJob? job)
                ? job
                : throw new InvalidOperationException("Missing test job.");
        }
    }

    private sealed class FakeModerator : IWeaponContentModerator
    {
        private readonly Func<WeaponGenerationDecision> decision;

        public FakeModerator(Func<WeaponGenerationDecision> decision)
        {
            this.decision = decision;
        }

        public Task<WeaponGenerationDecision> ModerateAsync(
            WeaponGenerationRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(decision());
        }
    }

    private sealed class FakeBudget : IWeaponGenerationBudgetGate
    {
        private readonly Func<WeaponGenerationDecision> decision;

        public FakeBudget(Func<WeaponGenerationDecision> decision)
        {
            this.decision = decision;
        }

        public int CallCount { get; private set; }

        public Task<WeaponGenerationDecision> TryReserveAsync(
            WeaponGenerationRequest request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            return Task.FromResult(decision());
        }
    }

    private sealed class FakeProvider : IWeaponImageProvider
    {
        public int CallCount { get; private set; }
        public Exception? Exception { get; set; }
        public bool WaitForCancellation { get; set; }

        public async Task<GeneratedWeaponImage> GenerateAsync(
            WeaponGenerationRequest request,
            CancellationToken cancellationToken)
        {
            CallCount++;
            if (Exception is not null)
            {
                throw Exception;
            }

            if (WaitForCancellation)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return new GeneratedWeaponImage(
                new byte[] { 0x89, 0x50, 0x4E, 0x47 },
                "fake-provider",
                "fake-model",
                "provider-request-1");
        }
    }

    private sealed class FakeValidator : IGeneratedWeaponImageValidator
    {
        private readonly Func<WeaponGenerationDecision> decision;

        public FakeValidator(Func<WeaponGenerationDecision> decision)
        {
            this.decision = decision;
        }

        public Task<WeaponGenerationDecision> ValidateAsync(
            WeaponGenerationRequest request,
            GeneratedWeaponImage image,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(decision());
        }
    }

    private sealed class FakeAssetStore : IGeneratedWeaponAssetStore
    {
        public int CallCount { get; private set; }

        public Task<string> SaveAsync(
            WeaponGenerationRequest request,
            GeneratedWeaponImage image,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            return Task.FromResult($"weapons/{request.RequestId}/manifest.json");
        }
    }
}
