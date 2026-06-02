using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace UArtFan.ViewModels
{
    public class EditProfileViewModel
    {
        [Required]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        public string? Bio { get; set; }
        public string? Location { get; set; }
        public string? AvatarUrl { get; set; }
        public IFormFile? AvatarFile { get; set; }
    }
}
