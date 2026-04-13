// Pages/StaffApplications.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Pages
{
    public class StaffApplicationsModel : PageModel
    {
        private readonly AppDbContext _context;

        public List<StaffApplicantDto> Applications { get; set; } = new();
        public List<Specialty> Specialties { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? SearchQuery { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? SpecialtyFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? SortBy { get; set; } = "AvgScore";

        public StaffApplicationsModel(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return RedirectToPage("/Login");
            }

            Specialties = await _context.Specialties.ToListAsync();

            var query = _context.Applications
                .Include(a => a.Applicant)
                .Include(a => a.Specialty)
                .AsQueryable();

            if (SpecialtyFilter.HasValue && SpecialtyFilter.Value > 0)
            {
                query = query.Where(a => a.SpecialtyId == SpecialtyFilter.Value);
            }

            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var normalized = SearchQuery.Trim().ToLower();
                query = query.Where(a => a.Applicant.FullName.ToLower().Contains(normalized));
            }

            query = SortBy?.ToLower() switch
            {
                "specialty" => query.OrderBy(a => a.Specialty.Name),
                "avg_asc" => query.OrderBy(a => a.Applicant.AvgScore),
                _ => query.OrderByDescending(a => a.Applicant.AvgScore)
            };

            var apps = await query
                .Select(a => new StaffApplicantDto
                {
                    ApplicationId = a.Id,
                    ApplicantId = a.ApplicantId,
                    FullName = a.Applicant.FullName,
                    PassportSeries = a.Applicant.PassportSeries,
                    PassportNumber = a.Applicant.PassportNumber,
                    AvgScore = a.Applicant.AvgScore,
                    EducationLevel = a.Applicant.EducationLevel,
                    SpecialtyCode = a.Specialty.Code,
                    SpecialtyName = a.Specialty.Name,
                    SubmittedAt = a.SubmittedAt,
                    IsEnrolled = a.IsEnrolled,
                    PassportScan = a.Applicant.PassportScan,
                    AttestatScan = a.Applicant.AttestatScan,
                    Photo = a.Applicant.Photo
                })
                .ToListAsync();

            Applications = apps;
            return Page();
        }

        // 🔥 АННУЛИРОВАНИЕ ЗАЯВКИ — полное удаление из системы
        public async Task<IActionResult> OnPostAnnulApplicationAsync(int applicantId)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            // Найти заявку по ApplicantId
            var application = await _context.Applications
                .FirstOrDefaultAsync(a => a.ApplicantId == applicantId);

            if (application == null)
            {
                return RedirectToPage();
            }

            // ❗ Нельзя анулировать зачисленного (опциональная защита)
            if (application.IsEnrolled)
            {
                return RedirectToPage();
            }

            // Удаляем в правильном порядке
            _context.Applications.Remove(application);

            var applicant = await _context.Applicants.FindAsync(applicantId);
            if (applicant != null)
            {
                _context.Applicants.Remove(applicant);
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.ApplicantId == applicantId);
            if (user != null)
            {
                _context.Users.Remove(user);
            }

            await _context.SaveChangesAsync();
            return RedirectToPage();
        }

        // Экспорт (если используется)
        public async Task<IActionResult> OnPostExportAsync(string format)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var allSpecialties = await _context.Specialties.ToListAsync();
            var topLists = new List<TopApplicantDto>();

            foreach (var spec in allSpecialties)
            {
                var top25 = await _context.Applications
                    .Include(a => a.Applicant)
                    .Where(a => a.SpecialtyId == spec.Id)
                    .OrderByDescending(a => a.Applicant.AvgScore)
                    .ThenBy(a => a.SubmittedAt)
                    .Take(25)
                    .Select(a => new TopApplicantDto
                    {
                        Rank = 0,
                        FullName = a.Applicant.FullName,
                        AvgScore = a.Applicant.AvgScore,
                        SpecialtyCode = spec.Code,
                        SpecialtyName = spec.Name
                    })
                    .ToListAsync();

                for (int i = 0; i < top25.Count; i++)
                {
                    top25[i].Rank = i + 1;
                    topLists.Add(top25[i]);
                }
            }

            if (format == "excel")
            {
                var csv = new System.Text.StringBuilder();
                csv.AppendLine("Место;ФИО;Средний балл;Специальность (код);Специальность");
                foreach (var item in topLists)
                {
                    csv.AppendLine($"{item.Rank};{item.FullName};{item.AvgScore:F2};{item.SpecialtyCode};{item.SpecialtyName}");
                }
                return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"Рейтинг_{DateTime.UtcNow:yyyy-MM-dd}.csv");
            }
            else if (format == "word")
            {
                var html = $@"
<!DOCTYPE html>
<html>
<head><meta charset='utf-8'/><title>Рейтинг</title>
<style>table{{width:100%;border-collapse:collapse;}}th,td{{border:1px solid #000;padding:8px;}}</style>
</head>
<body>
<h2>Рейтинговые списки (ТОП-25)</h2>
<table>
<thead><tr><th>Место</th><th>ФИО</th><th>Ср. балл</th><th>Специальность</th></tr></thead>
<tbody>";
                foreach (var item in topLists.GroupBy(x => x.SpecialtyCode))
                {
                    html += $"<tr><td colspan='4' style='background:#eee;'><strong>{item.First().SpecialtyCode} — {item.First().SpecialtyName}</strong></td></tr>";
                    foreach (var row in item)
                    {
                        html += $"<tr><td>{row.Rank}</td><td>{row.FullName}</td><td>{row.AvgScore:F2}</td><td>{row.SpecialtyName}</td></tr>";
                    }
                }
                html += "</tbody></table></body></html>";
                return File(System.Text.Encoding.UTF8.GetBytes(html), "application/msword", $"Рейтинг_{DateTime.UtcNow:yyyy-MM-dd}.doc");
            }

            return RedirectToPage();
        }
    }

    // DTO для отображения заявок
    public class StaffApplicantDto
    {
        public int ApplicationId { get; set; }
        public int ApplicantId { get; set; }
        // ⚠️ UserId УДАЛЁН — Applicant не имеет свойства User
        public string FullName { get; set; } = string.Empty;
        public string PassportSeries { get; set; } = string.Empty;
        public string PassportNumber { get; set; } = string.Empty;
        public decimal AvgScore { get; set; }
        public string EducationLevel { get; set; } = string.Empty;
        public string SpecialtyCode { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public bool IsEnrolled { get; set; }
        public string PassportScan { get; set; } = string.Empty;
        public string AttestatScan { get; set; } = string.Empty;
        public string Photo { get; set; } = string.Empty;
    }

    public class TopApplicantDto
    {
        public int Rank { get; set; }
        public string FullName { get; set; } = string.Empty;
        public decimal AvgScore { get; set; }
        public string SpecialtyCode { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
    }
    public class SpecialtyRatingDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int ApplicationCount { get; set; }
        public decimal MaxScore { get; set; }
    }
}