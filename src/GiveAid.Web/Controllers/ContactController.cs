using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GiveAid.Web.Controllers;

/// <summary>Contact Us page; submissions become queries the admin can reply to.</summary>
public class ContactController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public ContactController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db; _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = new ContactViewModel();
        if (User.Identity?.IsAuthenticated == true)
        {
            var u = await _users.GetUserAsync(User);
            if (u != null) { vm.Name = u.FullName; vm.Email = u.Email ?? ""; }
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("forms")]
    public async Task<IActionResult> Index(ContactViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        _db.Queries.Add(new ContactQuery
        {
            UserId = User.Identity?.IsAuthenticated == true ? _users.GetUserId(User) : null,
            Name = vm.Name, Email = vm.Email, Subject = vm.Subject, Message = vm.Message
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Thank you for contacting us. Our team will reply by e-mail soon.";
        return RedirectToAction(nameof(Index));
    }
}
