using UA.Framework.Security;
using Microsoft.EntityFrameworkCore;

namespace UA.DataAccess.Tests.Common;

public class AuditInterceptorTests(SqlServerFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Insert_and_update_set_the_audit_columns()
    {
        var clock = new FixedClock();
        var user = new FakeUser { UserId = 7 };
        var createdAt = clock.Now;
        await using var context = fixture.CreateProbeContext(clock, user);

        var probe = new Probe { Name = "বাংলা" };
        context.Add(probe);
        await context.SaveChangesAsync(Token);

        clock.Now = createdAt.AddHours(2);
        user.UserId = 8;
        probe.Name = "changed";
        await context.SaveChangesAsync(Token);

        var saved = await context.Set<Probe>().AsNoTracking().SingleAsync(p => p.Id == probe.Id, Token);
        Assert.Equal((createdAt, 7), (saved.CreatedAt, saved.CreatedBy));
        Assert.Equal((createdAt.AddHours(2), 8), (saved.UpdatedAt, saved.UpdatedBy));
    }

    [Fact]
    public async Task A_job_writes_its_rows_as_the_person_who_asked_for_it()
    {
        var auditContext = new AuditContext();
        await using var context = fixture.CreateProbeContext(new FixedClock(), new FakeUser(), auditContext);
        var ofVisitor = new Probe { Name = "visitor" };
        var ofJob = new Probe { Name = "job" };

        auditContext.UserId = 8; // a link was used, but nobody is signed in
        context.Add(ofVisitor);
        await context.SaveChangesAsync(Token);
        auditContext.RunAs(9, null);
        context.Add(ofJob);
        await context.SaveChangesAsync(Token);

        Assert.Null(ofVisitor.CreatedBy);
        Assert.Equal(9, ofJob.CreatedBy);
    }

    [Fact]
    public async Task Updating_a_detached_entity_keeps_who_created_it()
    {
        var user = new FakeUser { UserId = 7 };
        var probe = new Probe { Name = "original" };
        await using (var context = fixture.CreateProbeContext(new FixedClock(), user))
        {
            context.Add(probe);
            await context.SaveChangesAsync(Token);
        }

        await using var second = fixture.CreateProbeContext(new FixedClock(), user);
        second.Update(new Probe { Id = probe.Id, Name = "edited", RowVersion = probe.RowVersion });
        await second.SaveChangesAsync(Token);

        var saved = await second.Set<Probe>().AsNoTracking().SingleAsync(p => p.Id == probe.Id, Token);
        Assert.Equal("edited", saved.Name);
        Assert.Equal((probe.CreatedAt, 7), (saved.CreatedAt, saved.CreatedBy));
    }
}
