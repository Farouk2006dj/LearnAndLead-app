using System.ComponentModel.DataAnnotations;

namespace LearnAndLeadBackend.BLL.DTOs.Auth
{
    public class ChangePasswordRequest
    {
        [Required, MinLength(8), MaxLength(72)] public string currentPassword { get; set; } = "";
        [Required, MinLength(8), MaxLength(72)] public string newPassword { get; set; } = "";

        [Required, MinLength(8), MaxLength(72), Compare(nameof(newPassword), ErrorMessage = "Passwords do not match.")]
        public string confirmPassword { get; set; } = "";

    }
}
