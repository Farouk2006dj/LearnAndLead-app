using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.User
{
    public enum UserSortBy
    {
        UserId,
        Name,
        Email,
        Role,
        RegisteredAt
    }
    public class UserFilterDto
    {
        public string? Search { get; set; }// name/email
        public byte? Role { get; set; }

        //filter by registration period
        public DateTime? CreatedAtFrom { get; set; }
        public DateTime? CreatedAtTo { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        [EnumDataType(typeof(UserSortBy))]
        public UserSortBy SortBy { get; set; } = UserSortBy.UserId;

        public bool Descending { get; set; } = false;
    }
}
