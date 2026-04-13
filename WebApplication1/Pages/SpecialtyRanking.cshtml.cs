using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Pages
{
    public class SpecialtyRatingModel : PageModel
    {
        private readonly AppDbContext _context;

        // Добавляем Id специальности для передачи в формы
        public int SpecialtyId { get; set; } // <-- Новое свойство!
        public string SpecialtyCode { get; set; } = string.Empty;
        public string SpecialtyName { get; set; } = string.Empty;
        public int TotalApplicants { get; set; }
        public decimal MaxScore { get; set; }
        public int BudgetPlaces { get; set; } = 25;
        public List<ApplicantRatingDto> Applicants { get; set; } = new();

        public SpecialtyRatingModel(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return RedirectToPage("/Login");
            }

            var specialty = await _context.Specialties.FindAsync(id);
            if (specialty == null)
            {
                return NotFound();
            }

            // Устанавливаем Id, Code и Name
            SpecialtyId = specialty.Id;
            SpecialtyCode = specialty.Code;
            SpecialtyName = specialty.Name;

            var applications = await _context.Applications
                .Include(a => a.Applicant)
                .Where(a => a.SpecialtyId == id)
                .OrderByDescending(a => a.Applicant.AvgScore)
                .ThenBy(a => a.SubmittedAt)
                .ToListAsync();

            TotalApplicants = applications.Count;
            MaxScore = TotalApplicants > 0 ? applications.Max(a => a.Applicant.AvgScore) : 0m;

            Applicants = applications.Select((a, index) => new ApplicantRatingDto
            {
                Rank = index + 1,
                FullName = a.Applicant.FullName,
                PassportSeries = a.Applicant.PassportSeries,
                PassportNumber = a.Applicant.PassportNumber,
                AvgScore = a.Applicant.AvgScore,
                SubmittedAt = a.SubmittedAt,
                Photo = a.Applicant.Photo,
                PassportScan = a.Applicant.PassportScan,
                AttestatScan = a.Applicant.AttestatScan,
                IsEnrolled = a.IsEnrolled,
                ApplicationId = a.Id,
                ApplicantId = a.ApplicantId
            }).ToList();

            return Page();
        }

        // === ЗАЧИСЛИТЬ ПЕРВЫЕ 25 ===
        public async Task<IActionResult> OnPostEnrollTop25Async(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var applications = await _context.Applications
                .Where(a => a.SpecialtyId == id)
                .OrderByDescending(a => a.Applicant.AvgScore)
                .ThenBy(a => a.SubmittedAt)
                .Take(25)
                .ToListAsync();

            foreach (var app in applications)
            {
                app.IsEnrolled = true;
            }

            await _context.SaveChangesAsync();
            return RedirectToPage(new { id = id });
        }

        // === СБРОСИТЬ ЗАЧИСЛЕНИЯ ===
        public async Task<IActionResult> OnPostResetEnrollmentsAsync(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var applications = await _context.Applications
                .Where(a => a.SpecialtyId == id)
                .ToListAsync();

            foreach (var app in applications)
            {
                app.IsEnrolled = false;
            }

            await _context.SaveChangesAsync();
            return RedirectToPage(new { id = id });
        }

        // === СФОРМИРОВАТЬ ПРИКАЗ ===
        public async Task<IActionResult> OnPostGenerateOrderAsync(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var specialty = await _context.Specialties.FindAsync(id);
            if (specialty == null)
            {
                return NotFound();
            }

            var enrolledApplications = await _context.Applications
                .Include(a => a.Applicant)
                .Where(a => a.SpecialtyId == id && a.IsEnrolled)
                .OrderByDescending(a => a.Applicant.AvgScore)
                .ThenBy(a => a.SubmittedAt)
                .ToListAsync();

            if (!enrolledApplications.Any())
            {
                enrolledApplications = await _context.Applications
                    .Include(a => a.Applicant)
                    .Where(a => a.SpecialtyId == id)
                    .OrderByDescending(a => a.Applicant.AvgScore)
                    .ThenBy(a => a.SubmittedAt)
                    .Take(25)
                    .ToListAsync();
            }

            var orderData = enrolledApplications.Select((a, index) => new
            {
                Rank = index + 1,
                FullName = a.Applicant.FullName,
                AvgScore = a.Applicant.AvgScore,
                SubmittedAt = a.SubmittedAt.ToString("dd.MM.yyyy HH:mm")
            }).ToList();

            var html = $@"
<!DOCTYPE html>
<html>
<head><meta charset='utf-8'/><title>Приказ о зачислении</title>
<style>
    body {{ font-family: Arial, sans-serif; margin: 2cm; }}
    h1, h2 {{ text-align: center; margin-bottom: 1cm; }}
    table {{ width: 100%; border-collapse: collapse; margin-top: 1cm; }}
    th, td {{ border: 1px solid #000; padding: 8px; text-align: left; }}
    th {{ background-color: #f2f2f2; }}
    .footer {{ margin-top: 2cm; text-align: center; font-size: 0.9em; }}
</style>
</head>
<body>
    <h2>ПРИКАЗ № ___ от «___» ___________ 2025 г.</h2>
    <h1>О ЗАЧИСЛЕНИИ В КОЛЛЕДЖ</h1>
    <p><strong>Специальность:</strong> {specialty.Code} — {specialty.Name}</p>
    <p><strong>Дата формирования приказа:</strong> {DateTime.UtcNow:dd.MM.yyyy}</p>
    <p><strong>Количество зачисленных:</strong> {orderData.Count}</p>

    <table>
        <thead>
            <tr>
                <th>№ п/п</th>
                <th>ФИО абитуриента</th>
                <th>Средний балл</th>
                <th>Дата подачи заявления</th>
            </tr>
        </thead>
        <tbody>";

            foreach (var item in orderData)
            {
                html += $"<tr><td>{item.Rank}</td><td>{item.FullName}</td><td>{item.AvgScore:F2}</td><td>{item.SubmittedAt}</td></tr>";
            }

            html += @"
        </tbody>
    </table>

    <div class='footer'>
        <p>Начальник приёмной комиссии: ___________________ /Ф.И.О./</p>
        <p>Директор колледжа: ___________________ /Ф.И.О./</p>
        <p>М.П.</p>
    </div>
</body>
</html>";

            return File(System.Text.Encoding.UTF8.GetBytes(html), "application/msword", $"Приказ_о_зачислении_{specialty.Code}_{DateTime.UtcNow:yyyy-MM-dd}.doc");
        }

        // === ЭКСПОРТ ВСЕГО РЕЙТИНГА ===
        public async Task<IActionResult> OnPostExportAsync(int id, string format)
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var specialty = await _context.Specialties.FindAsync(id);
            if (specialty == null)
            {
                return NotFound();
            }

            var applications = await _context.Applications
                .Include(a => a.Applicant)
                .Where(a => a.SpecialtyId == id)
                .OrderByDescending(a => a.Applicant.AvgScore)
                .ThenBy(a => a.SubmittedAt)
                .ToListAsync();

            var data = applications.Select((a, index) => new
            {
                Rank = index + 1,
                FullName = a.Applicant.FullName,
                AvgScore = a.Applicant.AvgScore,
                SubmittedAt = a.SubmittedAt.ToString("dd.MM.yyyy HH:mm"),
                Status = a.IsEnrolled ? "Зачислен" : (index + 1 <= 25 ? "Реком. к зачислению" : "")
            }).ToList();

            if (format == "excel")
            {
                var csv = new System.Text.StringBuilder();
                csv.AppendLine("Место;ФИО;Средний балл;Дата подачи;Статус");
                foreach (var item in data)
                {
                    csv.AppendLine($"{item.Rank};{item.FullName};{item.AvgScore:F2};{item.SubmittedAt};{item.Status}");
                }
                return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"Рейтинг_{specialty.Code}_{DateTime.UtcNow:yyyy-MM-dd}.csv");
            }
            else if (format == "word")
            {
                var html = $@"
<!DOCTYPE html>
<html>
<head><meta charset='utf-8'/><title>Рейтинг {specialty.Code}</title>
<style>table{{width:100%;border-collapse:collapse;}}th,td{{border:1px solid #000;padding:8px;}}</style>
</head>
<body>
<h2>Рейтинг по специальности: {specialty.Code} — {specialty.Name}</h2>
<table>
<thead><tr><th>Место</th><th>ФИО</th><th>Ср. балл</th><th>Дата подачи</th><th>Статус</th></tr></thead>
<tbody>";
                foreach (var item in data)
                {
                    html += $"<tr><td>{item.Rank}</td><td>{item.FullName}</td><td>{item.AvgScore:F2}</td><td>{item.SubmittedAt}</td><td>{item.Status}</td></tr>";
                }
                html += "</tbody></table></body></html>";
                return File(System.Text.Encoding.UTF8.GetBytes(html), "application/msword", $"Рейтинг_{specialty.Code}_{DateTime.UtcNow:yyyy-MM-dd}.doc");
            }

            return RedirectToPage(new { id = id });
        }
    }

    public class ApplicantRatingDto
    {
        public int Rank { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string PassportSeries { get; set; } = string.Empty;
        public string PassportNumber { get; set; } = string.Empty;
        public decimal AvgScore { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string Photo { get; set; } = string.Empty;
        public string PassportScan { get; set; } = string.Empty;
        public string AttestatScan { get; set; } = string.Empty;
        public bool IsEnrolled { get; set; }
        public int ApplicationId { get; set; }
        public int ApplicantId { get; set; }
    }
}