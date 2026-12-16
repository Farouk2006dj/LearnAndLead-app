using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class LoginDto
    {
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
        [Required] public string Password { get; set; } = "";
    }
}
