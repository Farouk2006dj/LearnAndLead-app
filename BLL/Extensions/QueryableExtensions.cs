using LearnAndLeadBackend.BLL.Helpers;
using Microsoft.EntityFrameworkCore;

namespace LearnAndLeadBackend.BLL.Extensions
{
    public static class QueryableExtensions
    {
        private const int MaxPageSize = 100;

        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            this IQueryable<T> query, int page, int pageSize)
        {
            page = Math.Max(page, 1);                      // page=0 or negative becomes 1
            pageSize = Math.Clamp(pageSize, 1, MaxPageSize); // Forces the value into the range 1 to 100. 0 becomes 1, and 1000000 becomes 100.
            var totalCount = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<T>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }
    }
}
