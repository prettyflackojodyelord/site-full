using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Znanie.Data;

namespace Znanie.Pages;

public class ContactsModel(StoreDbContext db) : PageModel
{
    [BindProperty]
    public FeedbackInput Input { get; set; } = new();

    [TempData]
    public bool Submitted { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            return Page();
        }

        db.FeedbackEntries.Add(new FeedbackEntry
        {
            Name = Input.Name.Trim(),
            Email = Input.Email.Trim(),
            Phone = string.IsNullOrWhiteSpace(Input.Phone) ? null : Input.Phone.Trim(),
            Message = Input.Message.Trim(),
        });
        await db.SaveChangesAsync(cancellationToken);
        Submitted = true;
        return RedirectToPage("/Contacts", pageHandler: null, routeValues: null, fragment: "feedback");
    }

    public sealed class FeedbackInput
    {
        [Display(Name = "Имя"), Required(ErrorMessage = "Укажите имя."), StringLength(100)]
        public string Name { get; set; } = "";

        [Display(Name = "Электронная почта"), Required(ErrorMessage = "Укажите электронную почту.")]
        [EmailAddress(ErrorMessage = "Укажите корректный адрес электронной почты."), StringLength(254)]
        public string Email { get; set; } = "";

        [Display(Name = "Телефон (необязательно)"), StringLength(32)]
        [RegularExpression(@"\+?[0-9][0-9 ()-]{4,30}", ErrorMessage = "Укажите телефон цифрами с кодом города или страны.")]
        public string? Phone { get; set; }

        [Display(Name = "Сообщение"), Required(ErrorMessage = "Введите сообщение."), StringLength(4000)]
        public string Message { get; set; } = "";
    }
}
