using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApplication1.Pages
{
    public class LogoutModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Очищаем сессию
            HttpContext.Session.Clear();

            // Удаляем куки аутентификации
            Response.Cookies.Delete(".AspNetCore.Session");

            // Редирект на страницу входа
            return RedirectToPage("/Login");
        }
    }
}