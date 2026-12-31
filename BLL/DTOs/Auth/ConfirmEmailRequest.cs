using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class ConfirmEmailRequest
    {
        [Required]
        public string Token { get; set; } = "";
    }
}
