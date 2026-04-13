// Pages/MyRanking.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;

namespace WebApplication1.Pages
{
    public class MyRankingModel : PageModel
    {
        private readonly AppDbContext _context;

        public string SpecialtyName { get; set; } = "—";
        public string SpecialtyCode { get; set; } = "—";
        public decimal AvgScore { get; set; }
        public int Rank { get; set; } = -1;
        public int TotalApplicants { get; set; }
        public string FullName { get; set; } = "—";
        public bool HasApplication { get; set; } = false;
        public string ErrorMessage { get; set; } = string.Empty;

        public MyRankingModel(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            // Получаем данные сессии
            var userId = HttpContext.Session.GetInt32("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (userRole == "Администратор")
            {
                return RedirectToPage("/AdminUsers");
            }
            if (userRole == "Сотрудник")
            {
                return RedirectToPage("/StaffApplications");
            }
            if (userId == null)
            {
                return RedirectToPage("/Login");
            }

            // Загружаем пользователя с данными
            var user = await _context.Users
                .Include(u => u.Applicant)
                .ThenInclude(a => a.Applications)
                .ThenInclude(app => app.Specialty)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user?.Applicant == null)
            {
                ErrorMessage = "У вас нет заявления на поступление.";
                return Page();
            }

            FullName = user.FullName;

            var application = user.Applicant.Applications.FirstOrDefault();
            if (application == null)
            {
                ErrorMessage = "Не найдено заявление на специальность.";
                return Page();
            }

            HasApplication = true;
            AvgScore = user.Applicant.AvgScore;
            SpecialtyName = application.Specialty.Name;
            SpecialtyCode = application.Specialty.Code;

            // Получаем всех абитуриентов по этой специальности
            var applicantsWithScores = await _context.Applications
                .Include(app => app.Applicant)
                .Where(app => app.SpecialtyId == application.SpecialtyId)
                .OrderByDescending(app => app.Applicant.AvgScore)
                .ThenBy(app => app.SubmittedAt) // при равных баллах — кто раньше подал
                .Select(app => app.ApplicantId)
                .ToListAsync();

            TotalApplicants = applicantsWithScores.Count;
            Rank = applicantsWithScores.IndexOf(user.ApplicantId.Value) + 1; // +1, так как индекс с 0

            return Page();
        }
    }
}