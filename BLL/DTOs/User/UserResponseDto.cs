namespace LearnAndLeadBackend.BLL.DTOs.User
{
    public class UserResponseDto
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = null!;

        public string LastName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? Phone { get; set; }

        public string Role { get; set; } = null!;

        public DateTime RegisteredAt { get; set; }

        public bool IsActive { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }
}
