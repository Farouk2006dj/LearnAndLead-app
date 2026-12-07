using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.User
{
    public class UpdateUserDto
    {
        [Required, MaxLength(50)] public string FirstName { get; set; } = "";
        [Required, MaxLength(50)] public string LastName { get; set; } = "";
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
        public string? Phone { get; set; }
    }
}
