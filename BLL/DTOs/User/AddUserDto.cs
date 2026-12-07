using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.User
{
    public class AddUserDto
    {
        [Required, MaxLength(50)] public string FirstName { get; set; } = "";
        [Required, MaxLength(50)] public string LastName { get; set; } = "";
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
        [Required, MinLength(8)] public string Password { get; set; } = "";
        public string? Phone { get; set; }
        public byte Role { get; set; }

    }
}
