// Pages/AdminUsers.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Pages
{
    public class AdminUsersModel : PageModel
    {
        private readonly AppDbContext _context;

        // Список сотрудников
        public List<User> StaffUsers { get; set; } = new();

        // Поля для добавления
        [BindProperty]
        public string NewLogin { get; set; } = string.Empty;

        [BindProperty]
        public string NewFirstName { get; set; } = string.Empty;

        [BindProperty]
        public string NewMiddleName { get; set; } = string.Empty;

        [BindProperty]
        public string NewLastName { get; set; } = string.Empty;

        // Поля для изменения пароля
        [BindProperty]
        public int? ChangePasswordUserId { get; set; }

        [BindProperty]
        public string NewPassword { get; set; } = "123456";

        // Сообщения
        public string ErrorMessage { get; set; } = string.Empty;
        public string SuccessMessage { get; set; } = string.Empty;

        public AdminUsersModel(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
            {
                return RedirectToPage("/Login");
            }

            await LoadStaff();
            return Page();
        }

        // === ДОБАВЛЕНИЕ СОТРУДНИКА ===
        public async Task<IActionResult> OnPostAddStaffAsync()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return Forbid();

            if (string.IsNullOrWhiteSpace(NewFirstName) ||
                string.IsNullOrWhiteSpace(NewLastName))
            {
                ErrorMessage = "Имя и фамилия обязательны.";
                await LoadStaff();
                return Page();
            }

            // Определяем логин: либо введённый, либо сгенерированный
            string login = NewLogin?.Trim();

            if (string.IsNullOrWhiteSpace(login))
            {
                // Генерация логина по схеме user1, user2, user3...
                int counter = 1;
                do
                {
                    login = $"user{counter}";
                    counter++;
                } while (_context.Users.Any(u => u.Login == login));
            }
            else
            {
                // Проверяем, что введённый логин не занят
                if (await _context.Users.AnyAsync(u => u.Login == login))
                {
                    ErrorMessage = $"Логин '{login}' уже занят.";
                    await LoadStaff();
                    return Page();
                }
            }

            var user = new User
            {
                Login = login,
                Password = "123456", // стандартный пароль
                FirstName = NewFirstName.Trim(),
                MiddleName = NewMiddleName?.Trim() ?? string.Empty,
                LastName = NewLastName.Trim(),
                Role = "Сотрудник",
                IsActive = true,
                ApplicantId = null
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            SuccessMessage = $"Сотрудник '{user.FullName}' добавлен. Логин: {login}, Пароль: 123456";
            return RedirectToPage();
        }

        // === СБРОС ПАРОЛЯ НА 123456 ===
        public async Task<IActionResult> OnPostResetPasswordAsync(int id)
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return Forbid();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "Сотрудник");

            if (user == null)
            {
                ErrorMessage = "Сотрудник не найден.";
                await LoadStaff();
                return Page();
            }

            user.Password = "123456";
            await _context.SaveChangesAsync();

            SuccessMessage = $"Пароль для '{user.FullName}' сброшен на: 123456";
            return RedirectToPage();
        }

        // === ПОЛНОЕ УДАЛЕНИЕ ИЗ БД ===
        public async Task<IActionResult> OnPostDeletePermanentlyAsync(int id)
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return Forbid();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "Сотрудник");

            if (user == null)
            {
                ErrorMessage = "Сотрудник не найден.";
                await LoadStaff();
                return Page();
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            SuccessMessage = $"Сотрудник '{user.FullName}' удалён из базы данных.";
            return RedirectToPage();
        }

        // === ПОКАЗ ФОРМЫ ИЗМЕНЕНИЯ ПАРОЛЯ ===
        public async Task<IActionResult> OnPostShowChangePasswordFormAsync(int id)
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return Forbid();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.Role == "Сотрудник");

            if (user == null)
            {
                ErrorMessage = "Сотрудник не найден.";
                await LoadStaff();
                return Page();
            }

            // Подготавливаем форму
            ChangePasswordUserId = id;
            NewPassword = "123456";

            await LoadStaff();
            return Page();
        }

        // === СОХРАНЕНИЕ НОВОГО ПАРОЛЯ ===
        public async Task<IActionResult> OnPostChangePasswordAsync()
        {
            if (HttpContext.Session.GetString("UserRole") != "Администратор")
                return Forbid();

            if (!ChangePasswordUserId.HasValue)
            {
                ErrorMessage = "Не выбран сотрудник.";
                await LoadStaff();
                return Page();
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == ChangePasswordUserId.Value && u.Role == "Сотрудник");

            if (user == null)
            {
                ErrorMessage = "Сотрудник не найден.";
                await LoadStaff();
                return Page();
            }

            if (string.IsNullOrWhiteSpace(NewPassword))
            {
                ErrorMessage = "Пароль не может быть пустым.";
                await LoadStaff();
                return Page();
            }

            user.Password = NewPassword; // ⚠️ В продакшене — хешируйте!
            await _context.SaveChangesAsync();

            SuccessMessage = $"Пароль для '{user.FullName}' успешно изменён.";
            return RedirectToPage();
        }

        // Вспомогательный метод
        private async Task LoadStaff()
        {
            StaffUsers = await _context.Users
                .Where(u => u.Role == "Сотрудник")
                .ToListAsync();
        }
    }
}