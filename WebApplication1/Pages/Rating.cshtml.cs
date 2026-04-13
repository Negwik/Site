using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using AdmissionApp.Models;
using Microsoft.AspNetCore.Http;

namespace WebApplication1.Pages
{
    public class RatingModel : PageModel
    {
        private readonly AppDbContext _context;

        public List<SpecialtyRatingDto> Specialties { get; set; } = new();

        public RatingModel(AppDbContext context)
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

            // Запрос данных по всем специальностям
            var specialties = await _context.Specialties.ToListAsync();

            var ratingData = new List<SpecialtyRatingDto>();

            foreach (var spec in specialties)
            {
                var applications = await _context.Applications
                    .Where(a => a.SpecialtyId == spec.Id)
                    .Include(a => a.Applicant)
                    .ToListAsync();

                var applicationCount = applications.Count;
                var maxScore = applicationCount > 0 ? applications.Max(a => a.Applicant.AvgScore) : 0m;

                ratingData.Add(new SpecialtyRatingDto
                {
                    Id = spec.Id,
                    Code = spec.Code,
                    Name = spec.Name,
                    ApplicationCount = applicationCount,
                    MaxScore = maxScore
                });
            }

            Specialties = ratingData;
            return Page();
        }
    }
}