using System.ComponentModel.DataAnnotations;

namespace UArtFan.ViewModels
{
    public class RegisterViewModel
    {
        [Required]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }
}
