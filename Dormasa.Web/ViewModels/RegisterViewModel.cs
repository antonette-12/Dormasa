using System.ComponentModel.DataAnnotations;

namespace Dormasa.Web.ViewModels
{
    public class RegisterViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Please select your role.")]
        [RegularExpression("^(Student|Landlord)$", ErrorMessage = "Please select Student or Landlord.")]
        public string Role { get; set; } = "Student";

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile number is required.")]
        [RegularExpression(@"^(09|\+639)\d{2}[\s-]?\d{3}[\s-]?\d{4}$", ErrorMessage = "Enter a valid mobile number (e.g., 09XX XXX XXXX).")]
        [Display(Name = "Mobile number")]
        public string MobileNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email verification code is required.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the 6-digit code sent to your email.")]
        [Display(Name = "Email verification code")]
        public string VerificationCode { get; set; } = string.Empty;

        public bool CodeSent { get; set; }

        public bool AcceptTerms { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!AcceptTerms)
            {
                yield return new ValidationResult(
                    "You must agree to the Terms and Privacy Policy.",
                    new[] { nameof(AcceptTerms) });
            }
        }
    }
}
