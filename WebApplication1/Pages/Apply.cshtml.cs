// Pages/ApplyModel.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Text.RegularExpressions;

namespace WebApplication1.Pages
{
    public class ApplyModel : PageModel
    {
        private readonly AppDbContext _context;
        private readonly Services.EmailService _emailService;

        public List<Specialty> Specialties { get; set; } = new();
        public bool ShowSuccessMessage { get; set; } = false;
        public string GeneratedLogin { get; set; } = string.Empty;
        public string GeneratedPassword { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;

        [BindProperty] public string FirstName { get; set; } = string.Empty;
        [BindProperty] public string MiddleName { get; set; } = string.Empty;
        [BindProperty] public string LastName { get; set; } = string.Empty;
        [BindProperty] public string Email { get; set; } = string.Empty;

        [BindProperty] public string PassportSeries { get; set; } = string.Empty;
        [BindProperty] public string PassportNumber { get; set; } = string.Empty;
        [BindProperty] public string EducationLevel { get; set; } = "11";

        [BindProperty] public int Grade1 { get; set; } = 5;
        [BindProperty] public int Grade2 { get; set; } = 5;
        [BindProperty] public int Grade3 { get; set; } = 5;
        [BindProperty] public int Grade4 { get; set; } = 5;
        [BindProperty] public int Grade5 { get; set; } = 5;

        [BindProperty] public int? SpecialtyId { get; set; }

        [BindProperty] public IFormFile? PassportScanFile { get; set; }
        [BindProperty] public IFormFile? AttestatScanFile { get; set; }
        [BindProperty] public IFormFile? PhotoFile { get; set; }

        public ApplyModel(AppDbContext context, Services.EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var userRole = HttpContext.Session.GetString("UserRole");
                if (userRole == "Администратор")
                    return RedirectToPage("/AdminUsers");

                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId.HasValue && await _context.Users.AnyAsync(u => u.Id == userId.Value && u.ApplicantId.HasValue))
                    return RedirectToPage("/MyRanking");

                Specialties = await _context.Specialties.ToListAsync();
                return Page();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OnGetAsync ERROR: {ex}");
                throw;
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            try
            {
                var userRole = HttpContext.Session.GetString("UserRole");
                if (userRole == "Администратор")
                    return RedirectToPage("/AdminUsers");

                var userId = HttpContext.Session.GetInt32("UserId");
                if (userId.HasValue && await _context.Users.AnyAsync(u => u.Id == userId.Value && u.ApplicantId.HasValue))
                    return RedirectToPage("/MyRanking");

                await LoadSpecialties();

                // === ВАЛИДАЦИЯ: ФИО (заглавная буква) ===
                if (string.IsNullOrWhiteSpace(LastName) || char.IsLower(LastName[0]))
                {
                    ErrorMessage = "Фамилия должна начинаться с заглавной буквы.";
                    return Page();
                }
                if (string.IsNullOrWhiteSpace(FirstName) || char.IsLower(FirstName[0]))
                {
                    ErrorMessage = "Имя должно начинаться с заглавной буквы.";
                    return Page();
                }
                if (!string.IsNullOrEmpty(MiddleName) && char.IsLower(MiddleName[0]))
                {
                    ErrorMessage = "Отчество должно начинаться с заглавной буквы.";
                    return Page();
                }

                // === ВАЛИДАЦИЯ: Email ===
                if (string.IsNullOrWhiteSpace(Email) || !IsValidEmail(Email))
                {
                    ErrorMessage = "Укажите корректный email.";
                    return Page();
                }

                // === ВАЛИДАЦИЯ: Паспорт ===
                if (string.IsNullOrWhiteSpace(PassportSeries))
                {
                    ErrorMessage = "Серия паспорта обязательна.";
                    return Page();
                }
                if (PassportSeries.Length != 4 || !PassportSeries.All(char.IsDigit))
                {
                    ErrorMessage = "Серия паспорта: 4 цифры.";
                    return Page();
                }

                if (string.IsNullOrWhiteSpace(PassportNumber))
                {
                    ErrorMessage = "Номер паспорта обязателен.";
                    return Page();
                }
                if (PassportNumber.Length != 6 || !PassportNumber.All(char.IsDigit))
                {
                    ErrorMessage = "Номер паспорта: 6 цифр.";
                    return Page();
                }

                // === ВАЛИДАЦИЯ: Специальность ===
                if (!SpecialtyId.HasValue || SpecialtyId.Value <= 0)
                {
                    ErrorMessage = "Выберите специальность.";
                    return Page();
                }

                if (!await _context.Specialties.AnyAsync(s => s.Id == SpecialtyId.Value))
                {
                    ErrorMessage = "Недопустимая специальность.";
                    return Page();
                }

                // === Сохранение файлов ===
                string passportPath = SaveFile(PassportScanFile, "паспорт");
                if (!string.IsNullOrEmpty(ErrorMessage)) return Page();

                string attestaPath = SaveFile(AttestatScanFile, "аттестат");
                if (!string.IsNullOrEmpty(ErrorMessage)) return Page();

                string photoPath = SaveFile(PhotoFile, "фото");
                if (!string.IsNullOrEmpty(ErrorMessage)) return Page();

                // === Создание заявителя ===
                var applicant = new Applicant
                {
                    FullName = $"{LastName} {FirstName} {MiddleName}".Trim(),
                    PassportSeries = PassportSeries,
                    PassportNumber = PassportNumber,
                    EducationLevel = EducationLevel,
                    Grade1 = Grade1,
                    Grade2 = Grade2,
                    Grade3 = Grade3,
                    Grade4 = Grade4,
                    Grade5 = Grade5,
                    PassportScan = passportPath,
                    AttestatScan = attestaPath,
                    Photo = photoPath,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Applicants.Add(applicant);
                await _context.SaveChangesAsync();

                // === Создание пользователя ===
                var login = GenerateUniqueLogin();
                const string password = "123456";

                var user = new User
                {
                    Login = login,
                    Password = password,
                    FirstName = FirstName,
                    MiddleName = MiddleName,
                    LastName = LastName,
                    Role = "Абитуриент",
                    IsActive = true,
                    ApplicantId = applicant.Id
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // === Создание заявки ===
                var application = new Application
                {
                    ApplicantId = applicant.Id,
                    SpecialtyId = SpecialtyId.Value,
                    SubmittedAt = DateTime.UtcNow,
                    IsEnrolled = false
                };

                _context.Applications.Add(application);
                await _context.SaveChangesAsync();

                // === Отправка email ===
                try
                {
                    await _emailService.SendEmailAsync(
                        Email,
                        "Ваши данные для входа в систему приёма",
                        $@"Здравствуйте, {FirstName} {LastName}!

Вы успешно подали заявление в колледж.

Ваши данные для входа:
Логин: {login}
Пароль: {password}

Перейдите на сайт и войдите в личный кабинет для просмотра рейтинга.

С уважением,
Приёмная комиссия"
                    );
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка отправки email: {ex}");
                }

                ShowSuccessMessage = true;
                GeneratedLogin = login;
                GeneratedPassword = password;
                return Page();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"КРИТИЧЕСКАЯ ОШИБКА: {ex}");
                ErrorMessage = "Произошла ошибка при подаче заявления. Попробуйте позже.";
                return Page();
            }
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            }
            catch
            {
                return false;
            }
        }

        private string SaveFile(IFormFile? file, string docType)
        {
            if (file == null || file.Length == 0) return string.Empty;

            try
            {
                var allowed = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowed.Contains(ext))
                {
                    ErrorMessage = $"Недопустимый формат файла для {docType}.";
                    return string.Empty;
                }

                if (file.Length > 4 * 1024 * 1024)
                {
                    ErrorMessage = $"Файл «{docType}» слишком большой (макс. 4 МБ).";
                    return string.Empty;
                }

                var tempPath = Path.GetTempPath();
                var uploadsPath = Path.Combine(tempPath, "WebApplication1_uploads");
                Directory.CreateDirectory(uploadsPath);

                var fileName = $"{docType}_{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(uploadsPath, fileName);

                using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
                file.CopyTo(stream);

                return fileName;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ОШИБКА СОХРАНЕНИЯ {docType}: {ex}");
                ErrorMessage = $"Не удалось сохранить файл «{docType}».";
                return string.Empty;
            }
        }

        private async Task LoadSpecialties()
        {
            Specialties = await _context.Specialties.ToListAsync();
        }

        private string GenerateUniqueLogin()
        {
            int counter = 1;
            string login;
            string rolePrefix = "user";
            do
            {
                login = $"{rolePrefix}{counter}";
                counter++;
            } while (_context.Users.Any(u => u.Login == login));
            return login;
        }
    }
}