// Pages/StaffEdit.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Pages
{
    public class StaffEditModel : PageModel
    {
        private readonly AppDbContext _context;

        [BindProperty]
        public Applicant Applicant { get; set; } = new();

        public List<Specialty> Specialties { get; set; } = new();
        [BindProperty]
        public int CurrentSpecialtyId { get; set; }

        public StaffEditModel(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // ✅ Разрешаем доступ и Сотруднику, и Администратору
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return RedirectToPage("/Login");
            }

            var applicant = await _context.Applicants
                .Include(a => a.Applications)
                .ThenInclude(app => app.Specialty)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (applicant == null)
            {
                return NotFound();
            }

            Applicant = applicant;
            CurrentSpecialtyId = applicant.Applications.FirstOrDefault()?.SpecialtyId ?? 0;
            Specialties = await _context.Specialties.ToListAsync();
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // ✅ Та же проверка при сохранении
            if (userRole != "Сотрудник" && userRole != "Администратор")
            {
                return Forbid();
            }

            var existing = await _context.Applicants
                .Include(a => a.Applications)
                .FirstOrDefaultAsync(a => a.Id == Applicant.Id);

            if (existing == null)
            {
                return NotFound();
            }

            existing.FullName = Applicant.FullName.Trim();
            existing.PassportSeries = Applicant.PassportSeries;
            existing.PassportNumber = Applicant.PassportNumber;
            existing.EducationLevel = Applicant.EducationLevel;
            existing.Grade1 = Applicant.Grade1;
            existing.Grade2 = Applicant.Grade2;
            existing.Grade3 = Applicant.Grade3;
            existing.Grade4 = Applicant.Grade4;
            existing.Grade5 = Applicant.Grade5;

            var application = existing.Applications.FirstOrDefault();
            if (application != null && application.SpecialtyId != CurrentSpecialtyId)
            {
                application.SpecialtyId = CurrentSpecialtyId;
                application.SubmittedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return RedirectToPage("/StaffApplications");
        }
    }
}