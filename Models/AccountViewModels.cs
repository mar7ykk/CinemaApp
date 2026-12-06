using System.ComponentModel.DataAnnotations;

namespace CinemaApp.Models
{
    // Форма реєстрації
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Введіть ім'я")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Введіть пошту")]
        [EmailAddress(ErrorMessage = "Неправильний формат пошти")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Введіть номер телефону")]
        [RegularExpression(@"^0\d{9}$",
        ErrorMessage = "Введіть 10 цифр номера, починаючи з 0")]
        public string Number { get; set; }

        [Required(ErrorMessage = "Введіть пароль")]
        [StringLength(100, MinimumLength = 6,
            ErrorMessage = "Пароль має містити щонайменше 6 символів")]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required(ErrorMessage = "Повторіть пароль")]
        [Compare("Password", ErrorMessage = "Паролі не збігаються")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }
    }

    // Форма входу
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Введіть пошту або логін")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Введіть пароль")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}