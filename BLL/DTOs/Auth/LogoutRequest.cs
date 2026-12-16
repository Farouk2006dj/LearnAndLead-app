using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class LogoutRequest
    {
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
