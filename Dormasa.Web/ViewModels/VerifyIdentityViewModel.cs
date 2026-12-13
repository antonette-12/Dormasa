using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Dormasa.Web.ViewModels
{
    public class VerifyIdentityViewModel
    {
        [Required(ErrorMessage = "Please select an ID type.")]
        [Display(Name = "ID type")]
        public string IdType { get; set; } = "Driver's license";

        [Required(ErrorMessage = "Please upload the front of your ID.")]
        [Display(Name = "ID - front")]
        public IFormFile? IdFront { get; set; }

        [Required(ErrorMessage = "Please upload the back of your ID.")]
        [Display(Name = "ID - back")]
        public IFormFile? IdBack { get; set; }

        [Required(ErrorMessage = "Please upload a selfie holding your ID.")]
        [Display(Name = "Selfie holding your ID")]
        public IFormFile? SelfieWithId { get; set; }
    }
}