using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskFlow.DAL.Enums;

namespace TaskFlow.DAL.Common
{
	public static class QueryableExtensions
	{
		public static async Task<PageSlice<T>> ToPageAsync<T>(
			this IOrderedQueryable<T> query,
			int pageNumber,
			int pageSize,
			CancellationToken cancellationToken = default)
		{
			if (pageNumber < 1 || pageSize < 1)
				throw new ArgumentOutOfRangeException();

			var offset = checked((pageNumber - 1) * pageSize);

			var totalCount = await query
				.CountAsync(cancellationToken);

			var items = await query
				.Skip(offset)
				.Take(pageSize)
				.ToListAsync(cancellationToken);

			return new PageSlice<T>(items, totalCount);
		}



		public static IOrderedQueryable<T> OrderByDirection<T, TKey>(this IQueryable<T> query,
			Expression<Func<T, TKey>> keySelector,
			SortDirection direction)
		{
			return direction switch
			{
				SortDirection.Asc => query.OrderBy(keySelector),
				SortDirection.Desc => query.OrderByDescending(keySelector)
			};
		}
	}
}
