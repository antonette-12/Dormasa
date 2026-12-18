using System.ComponentModel.DataAnnotations;

namespace Dormasa.Web.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email verification code is required.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the 6-digit code sent to your email.")]
        [Display(Name = "Email verification code")]
        public string VerificationCode { get; set; } = string.Empty;

        public bool CodeSent { get; set; }

        [Display(Name = "Keep me logged in")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
