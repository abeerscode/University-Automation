using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;
using NSubstitute;
using UA.DataAccess.Interface.Common;
using UA.Entities.Common;
using UA.Entities.Students;

namespace UA.Facade.Tests.Fakes;

/// <summary>Substitutes for repositories that keep their rows in a list.</summary>
public static class FakeRepository
{
    /// <summary>The queries of the substitute also run through the async methods of EF Core.</summary>
    public static IRepository<T> AsRepository<T>(this List<T> rows)
        where T : EntityBase
    {
        var repository = Substitute.For<IRepository<T>>();
        repository.Query().Returns(_ => new AsyncQuery<T>(rows.AsQueryable().Expression));
        repository.AddAsync(Arg.Any<T>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var entity = call.Arg<T>();
            entity.Id = rows.Select(row => row.Id).DefaultIfEmpty().Max() + 1;
            rows.Add(entity);
            return Task.CompletedTask;
        });
        return repository;
    }

    /// <summary>A student has the student ID as the key.</summary>
    public static IRepository<Student> AsRepository(this List<Student> rows)
    {
        var repository = Substitute.For<IRepository<Student>>();
        repository.Query().Returns(_ => new AsyncQuery<Student>(rows.AsQueryable().Expression));
        repository.AddAsync(Arg.Do<Student>(rows.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        return repository;
    }

    /// <summary>Like <see cref="AsRepository{T}"/>; <c>Remove</c> takes the line out of the list.</summary>
    public static IDraftLineRepository<T> AsDraftLineRepository<T>(this List<T> rows)
        where T : EntityBase, IDraftLine
    {
        var repository = Substitute.For<IDraftLineRepository<T>>();
        repository.Query().Returns(_ => new AsyncQuery<T>(rows.AsQueryable().Expression));
        repository.AddAsync(Arg.Any<T>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var entity = call.Arg<T>();
            entity.Id = rows.Select(row => row.Id).DefaultIfEmpty().Max() + 1;
            rows.Add(entity);
            return Task.CompletedTask;
        });
        repository.When(r => r.Remove(Arg.Any<T>())).Do(call => rows.Remove(call.Arg<T>()));
        return repository;
    }

    private sealed class AsyncQuery<TRow>(Expression expression)
        : EnumerableQuery<TRow>(expression), IAsyncEnumerable<TRow>, IQueryable<TRow>
    {
        IQueryProvider IQueryable.Provider => new AsyncProvider(this);

        public async IAsyncEnumerator<TRow> GetAsyncEnumerator(CancellationToken cancellationToken = default)
        {
            await Task.CompletedTask;
            foreach (var row in this)
                yield return row;
        }
    }

    private sealed class AsyncProvider(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression) => inner.CreateQuery(expression);

        public IQueryable<TRow> CreateQuery<TRow>(Expression expression) => new AsyncQuery<TRow>(expression);

        public object? Execute(Expression expression) => inner.Execute(expression);

        public TResult Execute<TResult>(Expression expression) => inner.Execute<TResult>(expression);

        /// <summary>TResult is a task of the result type.</summary>
        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments()[0];
            var result = inner.Execute(expression);
            return (TResult)typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(resultType).Invoke(null, [result])!;
        }
    }
}
