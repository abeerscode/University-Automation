using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Implementation.Common;
using UA.Framework.Exceptions;

namespace UA.DataAccess.Tests.Common;

public class UnitOfWorkTests(SqlServerFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ProbeContext CreateContext() => fixture.CreateProbeContext(new FixedClock(), new FakeUser { UserId = 1 });

    [Fact]
    public async Task SR12_Second_of_two_simultaneous_edits_is_rejected()
    {
        await using var first = CreateContext();
        var probe = new Probe { Name = "start" };
        await new Repository<Probe>(first).AddAsync(probe, Token);
        await new UnitOfWork(first).SaveChangesAsync(Token);

        await using var second = CreateContext();
        var sameProbe = await new Repository<Probe>(second).GetByIdAsync(probe.Id, Token);
        probe.Name = "first";
        await new UnitOfWork(first).SaveChangesAsync(Token);

        sameProbe!.Name = "second";
        await Assert.ThrowsAsync<ConcurrencyException>(() => new UnitOfWork(second).SaveChangesAsync(Token));
    }

    [Fact]
    public async Task SR12_Failure_in_a_later_step_rolls_back_every_step()
    {
        await using var context = CreateContext();
        var unitOfWork = new UnitOfWork(context);
        var name = Guid.NewGuid().ToString();

        await Assert.ThrowsAsync<BusinessRuleException>(() => unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            context.Add(new Probe { Name = name });
            await unitOfWork.SaveChangesAsync(Token);
            context.Add(new Probe { Name = name });
            throw new BusinessRuleException("BR-00", "Step 2 failed.");
        }, Token));

        await unitOfWork.SaveChangesAsync(Token); // must not bring the discarded step back
        Assert.False(await context.Set<Probe>().AnyAsync(p => p.Name == name, Token));
    }

    [Fact]
    public async Task SR12_Nested_transactions_commit_together()
    {
        await using var context = CreateContext();
        var unitOfWork = new UnitOfWork(context);
        var name = Guid.NewGuid().ToString();

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            context.Add(new Probe { Name = name });
            await unitOfWork.ExecuteInTransactionAsync(() =>
            {
                context.Add(new Probe { Name = name });
                return Task.CompletedTask;
            }, Token);
        }, Token);

        await using var reader = CreateContext();
        Assert.Equal(2, await reader.Set<Probe>().CountAsync(p => p.Name == name, Token));
    }
}
