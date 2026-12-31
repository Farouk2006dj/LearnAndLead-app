using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class ResendVerificationRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = "";
    }
}
