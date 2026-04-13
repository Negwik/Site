using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using System.Security.Cryptography;
using System.Text;

namespace AdmissionApp.Pages
{
    public class LoginModel : PageModel
    {
        private readonly AppDbContext _context;

        [BindProperty]
        public string Username { get; set; } = string.Empty;

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        public string ErrorMessage { get; set; } = string.Empty;

        public LoginModel(AppDbContext context)
        {
            _context = context;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Заполните все поля";
                return Page();
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Login == Username && u.IsActive);

            if (user == null || user.Password != Password)
            {
                ErrorMessage = "Неверный логин или пароль";
                return Page();
            }

            // Сохраняем в сессии
            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserLogin", user.Login);
            HttpContext.Session.SetString("UserRole", user.Role);
            HttpContext.Session.SetString("UserName", user.FullName);

            // 🔑 КЛЮЧЕВОЙ БЛОК: перенаправление по ролям
            return user.Role switch
            {
                "Администратор" => RedirectToPage("/Index"),
                "Сотрудник" => RedirectToPage("/Index"),
                _ => RedirectToPage("/MyRanking") // абитуриент
            };
        }

        // Метод для хеширования пароля (добавим позже)
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }
}