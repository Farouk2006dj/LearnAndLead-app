using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class RegisterStudentDto
    {
        [Required, MaxLength(50)] public string FirstName { get; set; } = "";
        [Required, MaxLength(50)] public string LastName { get; set; } = "";
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
        public string? Phone { get; set; }
        [Required, MinLength(8), MaxLength(72)] public string Password { get; set; } = "";

    }
}
