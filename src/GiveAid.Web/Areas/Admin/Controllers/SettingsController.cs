using GiveAid.Web.Data;
using GiveAid.Web.Models;
using GiveAid.Web.Services;
using GiveAid.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>Edit site name, contact details, social links and donation note.</summary>
public class SettingsController : AdminBaseController
{
    private readonly ApplicationDbContext _db;
    private readonly ISiteSettingsService _settings;
    private readonly IFileStorage _files;

    public SettingsController(ApplicationDbContext db, ISiteSettingsService settings, IFileStorage files)
    {
        _db = db; _settings = settings; _files = files;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var s = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(x => x.Key, x => x.Value ?? "");
        string G(string k) => s.TryGetValue(k, out var v) ? v : "";
        return View(new SettingsViewModel
        {
            SiteName = G("SiteName"), Tagline = G("Tagline"), Phone = G("Phone"), Email = G("Email"), Address = G("Address"),
            WorkingHours = G("WorkingHours"), Facebook = G("Facebook"), Twitter = G("Twitter"), Instagram = G("Instagram"),
            YouTube = G("YouTube"), DonationNote = G("DonationNote"), FooterText = G("FooterText"),
            HeroImage = G("HeroImage"), AboutImage = G("AboutImage")
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SettingsViewModel vm)
    {
        var existing = await _db.SiteSettings.ToDictionaryAsync(x => x.Key);
        string? Current(string key) => existing.TryGetValue(key, out var r) ? r.Value : null;

        // The current pictures always come from the database, never from the posted form.
        vm.HeroImage = Current("HeroImage");
        vm.AboutImage = Current("AboutImage");
        if (!ModelState.IsValid) return View(vm);

        // Optional photo uploads (validated by IFileStorage: type, size and real image signature).
        var hero = vm.HeroImage;
        var about = vm.AboutImage;
        if (vm.RemoveHeroImage) { _files.Delete(hero); hero = null; }
        if (vm.RemoveAboutImage) { _files.Delete(about); about = null; }
        if (vm.HeroImageFile != null && vm.HeroImageFile.Length > 0)
        {
            var saved = await _files.SaveImageAsync(vm.HeroImageFile, "site");
            if (saved.Error != null) { ModelState.AddModelError(nameof(vm.HeroImageFile), saved.Error); return View(vm); }
            _files.Delete(hero);
            hero = saved.Path;
        }
        if (vm.AboutImageFile != null && vm.AboutImageFile.Length > 0)
        {
            var saved = await _files.SaveImageAsync(vm.AboutImageFile, "site");
            if (saved.Error != null) { ModelState.AddModelError(nameof(vm.AboutImageFile), saved.Error); return View(vm); }
            _files.Delete(about);
            about = saved.Path;
        }

        var values = new Dictionary<string, string?>
        {
            ["SiteName"] = vm.SiteName, ["Tagline"] = vm.Tagline, ["Phone"] = vm.Phone, ["Email"] = vm.Email, ["Address"] = vm.Address,
            ["WorkingHours"] = vm.WorkingHours, ["Facebook"] = vm.Facebook, ["Twitter"] = vm.Twitter, ["Instagram"] = vm.Instagram,
            ["YouTube"] = vm.YouTube, ["DonationNote"] = vm.DonationNote, ["FooterText"] = vm.FooterText,
            ["HeroImage"] = hero, ["AboutImage"] = about
        };
        foreach (var kv in values)
        {
            if (existing.TryGetValue(kv.Key, out var row)) row.Value = kv.Value;
            else _db.SiteSettings.Add(new SiteSetting { Key = kv.Key, Value = kv.Value });
        }
        await _db.SaveChangesAsync();
        _settings.Invalidate();
        await AuditAsync("AdminChangeSettings");
        TempData["Success"] = "Settings saved.";
        return RedirectToAction(nameof(Index));
    }
}
