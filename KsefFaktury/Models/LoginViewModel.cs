using System.ComponentModel.DataAnnotations;

namespace KsefFaktury.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Podaj login operatora.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Login musi mieć od 3 do 50 znaków.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Wprowadź hasło autoryzacyjne.")]
        [DataType(DataType.Password)]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$",
            ErrorMessage = "Hasło nie spełnia wymogów bezpieczeństwa (min. 8 znaków, wielka litera, cyfra i znak specjalny).")]
        public string Password { get; set; } = string.Empty;
    }
}