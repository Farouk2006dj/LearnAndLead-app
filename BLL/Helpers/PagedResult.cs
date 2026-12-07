using Microsoft.EntityFrameworkCore;

namespace LearnAndLeadBackend.BLL.Helpers
{
    public class PagedResult<T>
    {
        public List<T> Items { get; init; } = new();
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }


        //Calculated, not stored (=> means it’s computed each time you read it).
        //The (double) cast matters: 57 / 20 with integers gives 2 (the decimal is dropped),
        //but 57 / 20.0 gives 2.85.
        //Math.Ceiling rounds up to 3, because the last partial page still counts.
        //The (int) converts the result back to an integer.
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

        //Convenience flags for the frontend, so it knows whether to enable the “Next” and “Previous” buttons.
        public bool HasNext => Page < TotalPages;
        public bool HasPrevious => Page > 1;
    }


}
