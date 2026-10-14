# Give-AID - NGO Website (ASP.NET Core MVC, .NET 8)

eProject: **Give-AID (Non-Governmental Organization) website** built from the supplied
specification (`Project Specification - NGO` + `NGO-website`). ASP.NET Core MVC (.NET 8),
Entity Framework Core 8, SQL Server Express, ASP.NET Core Identity, Bootstrap 5.

> **Honest status note.** The environment this was generated in has no .NET SDK, so the
> project could **not be compiled, run or migrated there**. Everything was written carefully and
> checked with static scripts (brace balance, every action has its view, every view property exists
> on its model), but you should expect to do a first `dotnet build` yourself. If the compiler reports
> anything, it will be a small fix - please send me the error text and I will correct it.

---------------------------------------------------------------------------

## 1. Quick start (Windows)

**Prerequisites:** .NET 8 SDK, SQL Server Express instance named `SQLEXPRESS`
(the one shown in your SSMS screenshot: `.\SQLEXPRESS`, Windows Authentication), Visual Studio 2022 (optional).

### Option A - script (recommended, creates the migration for you)
```
setup.bat
```
Restores packages, installs `dotnet-ef`, creates the `InitialCreate` migration, creates the
`EProjectDb` database, seeds it and starts the site at **https://localhost:7100**.

### Option B - Visual Studio
1. Open `GiveAid.sln`, set **GiveAid.Web** as startup project.
2. *Tools > NuGet Package Manager > Package Manager Console*, default project `GiveAid.Web`:
   ```
   Add-Migration InitialCreate
   Update-Database
   ```
3. Press **F5**.

> If you press F5 *without* migrations, the app falls back to `EnsureCreated()` and still works,
> but you can no longer add migrations on top of that database. To switch to migrations later,
> run `reset-db.bat` first (drops the DB), then Option A/B.

Connection string (already configured in `src/GiveAid.Web/appsettings.json`):
```
Server=.\SQLEXPRESS;Database=EProjectDb;Trusted_Connection=True;TrustServerCertificate=True;
```

## 2. Login credentials (seeded)

| Role  | E-mail               | Password          |
|-------|----------------------|-------------------|
| Admin | admin@giveaid.org    | `Secure#Giv3Aid26` |
| User  | user@giveaid.org     | `Donor#Hope2026!`  |
| User  | bilal@giveaid.org, sara@giveaid.org, omar@giveaid.org | `Demo#Member2026` |

**Admin login:** sign in from the normal **Login** page - an administrator is taken to the dashboard automatically
(or use *your name > Admin Panel*). Typing `https://localhost:7100/Admin` in the address bar shows a **404 page** unless you are
already signed in as an administrator - no login form is shown there and nobody can log in through that URL.

**Optional hardening (off by default so the demo is easy to use):** in `src/GiveAid.Web/appsettings.json` set
`Security:RequireTwoFactorForAdmins` to `true` (administrators must set up an authenticator app first) and/or
`Security:RequireConfirmedEmail` to `true` (new members must click an e-mail link; with no SMTP server the link is shown on the page
in development and saved in `App_Data/outbox/`). Any member can switch 2FA on voluntarily under *Security & 2FA*.

Sample content (About pages, partners, NGOs, programmes, donations, testimonials) is fictional demo data - edit it in the Admin Panel.

## 3. Specification traceability

| Specification requirement | Where it is implemented |
|---|---|
| Menus: Home, Donate, Help Centre, About us, Our Partners, REGISTER; no blank space | `Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml` |
| Two modules: ADMIN and USER | Identity roles `Admin` / `User`; Admin area `/Admin`; member area `/Member` |
| Admin edits partners, about us, help centre, contact us, donation link | Admin: Partners, About pages, Help Centre, Site settings (contact details, donation note), Causes, Amount ranges |
| Donation categories chosen when paying (Children, Disabled, ...) | `DonationCause` (9 causes seeded exactly as in the snapshot), Admin > Causes |
| Sample snapshot: "choose your donation - by amount / by cause" | Home hero widget + `Views/Donate/Index.cshtml`; Admin > Amount ranges |
| Other partners with logos | `Partner` + logo upload; public `/Partners`; Admin > Partners |
| About us with 7 sub links, editable by admin | `AboutPage` seeded: What we do, Our mission, Our team, Career with us, Our achievements, Our supporters, Read about us; Admin > About pages |
| Contact Us page | `/Contact` (stored as queries) + editable contact details |
| Admin can view all registered members | Admin > Members (search, details, activate/deactivate) |
| Donate Us link: Amount, Cause | Admin > Amount ranges, Admin > Causes |
| List of associated NGOs, admin adds details | `Ngo`; Admin > NGOs; public `/Ngos` |
| Our Programmes: Education, Health Care, Privileged children | `Programme` with those 3 categories; Admin > Programmes; public `/Programmes` |
| Replying to queries | Admin > Queries (reply is saved, status set to Replied, e-mailed to the sender) |
| Gallery of programme images added by admin | Admin > Gallery (multi-upload); public `/Gallery` with lightbox |
| User registers (personal + professional data) | `/Account/Register` (name, e-mail, phone, DOB, city, profession, organisation) |
| Donate with cause; card transaction maintained with validation | `DonateController`: Credit/Debit card, Luhn check, expiry, CVV, range check; `Donation` stored with reference; receipt page |
| Invite friends by e-mail | Member > Invite Friends (`Invitation` records + e-mail) |
| Raise query | Member > My Queries > Raise a query; replies visible to the member |
| Interest in upcoming programmes | Programme details > "I'm interested"; Admin > Programme interests |
| User cannot edit site content | All content controllers are `[Authorize(Roles="Admin")]` |
| Admin edits / deletes a user's donation | Admin > Transactions (Edit / Delete buttons), Admin > Members > member page (per-donation Edit / Delete) |
| Admin edits / deletes a member | Admin > Members (Edit: profile, e-mail, active flag, password reset; Delete: removes member + their donations, interests, invitations) |
| Reports | Admin > Dashboard (charts) and Reports (by cause, month, donor, card type) + CSV export |

## 3b. Colour palette and navbar
The whole site and the Admin Panel use the approved **NGO Premium Color Palette**:

| Role | Colour |
|---|---|
| Primary Green (main brand, buttons) | `#10B981` |
| Dark Blue (secondary, hero/footer) | `#0F4C81` |
| Accent Blue (links, highlights) | `#3B82F6` |
| Light Green (section background) | `#E8F7F3` |
| Light Gray (cards / sections) | `#F8FAFC` |
| Dark Text (headings) | `#1F2937` |
| Medium Gray (secondary text) | `#6B7280` |

All colours live in the **FINAL PALETTE** block at the bottom of `wwwroot/css/site.css` and `wwwroot/css/admin.css` (CSS variables) - change them there to re-brand.

The navigation bar is a slim sticky white header: centred menu (Home, Donate, Help Centre, About us, Our Partners, Explore),
mega dropdowns with icons and descriptions, green animated underline, avatar account menu, shrink-on-scroll effect and a
full-width panel on mobile. Markup: `Views/Shared/_Layout.cshtml`; styles: "VVIP NAVBAR" block in `site.css`.

## 3c. Pictures
* **Real event photos** (your Give-AID banner photos, compressed for the web): 6 programme pictures (`wwwroot/images/programmes/pr1-6.jpg`),
  8 gallery pictures (`wwwroot/images/gallery/g1-8.jpg`) and one photo for each of the 9 causes (`wwwroot/images/causes/<cause-name>.jpg`).
  An older database that still points to the illustrations is switched to the photos automatically on the next start.
* Illustrated pictures (SVG) are used for the home-page hero panorama, the about / team / testimonial pictures, About-page banners and as a fallback
  for new causes without a photo.
* To use your own photos: Admin > Site settings > *Home page pictures* (hero and about photo); Admin > Programmes / NGOs / Partners / Gallery each have an image upload
  (JPG, JFIF, PNG, GIF or WEBP up to 3 MB). To change a cause picture replace its file in `wwwroot/images/causes/` keeping the name.

## 4. Project structure
```
GiveAid.sln
setup.bat / reset-db.bat
docs/ProjectDocumentation.md      (ER diagram, requirements, algorithms, GUI standards, test checklist)
src/GiveAid.Web/
  Program.cs                      startup, Identity, DI, routing, DB init
  Data/                           ApplicationDbContext, DbSeeder
  Models/                         entities (ApplicationUser, Donation, Programme, ...)
  ViewModels/                     form / page models
  Services/                       FileStorage, EmailService, CardValidator, SiteSettingsService, PagedResult
  Controllers/                    public + member controllers
  Areas/Admin/                    Admin Panel controllers + views
  Views/                          Razor views (public site)
  wwwroot/                        css, js, images (SVG logos & sample images), uploads/
```

## 5. Security features
**Authentication**
* ASP.NET Core Identity; passwords hashed with PBKDF2 (salted, per-user).
* Password policy: 10+ characters with upper, lower, digit and symbol; common passwords ("password123", "qwerty...") and passwords containing your e-mail name or your name are rejected.
* Account lock-out for 15 minutes after 5 wrong passwords (also wrong 2FA codes); rate limiting per IP on login, registration, password reset and public forms (HTTP 429).
* **Two-factor authentication** (authenticator app, QR code, one-time recovery codes) - optional for everyone, can be made mandatory for administrators; "remember this device" option.
* Optional e-mail confirmation before first login; forgot / reset password by a 2-hour single-use link (the answer never reveals whether an account exists).
* Sessions: HttpOnly + Secure + SameSite cookies, 2-hour sliding expiry, security stamp re-checked every minute; "Sign out other devices"; deactivated or deleted members are signed out immediately.

**Authorization**
* Role based: `Admin` (whole Admin Panel) and `User` (own account only). Every Admin controller is protected by an `[AdminOnly]` gate: anyone who is not a signed-in administrator gets a 404 page.
* Object-level checks: a member can open only their own receipts, donations and queries.
* Administrator accounts cannot be edited, deactivated or deleted from the member screens; admins cannot delete themselves.

**Protection and monitoring**
* Anti-forgery token validated on every POST (global filter), open-redirect protection on login.
* Security headers: Content-Security-Policy, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy, HSTS in production.
* **Security log** (Admin > Security log): logins, failures, lock-outs, 2FA changes, password resets and every admin edit/delete, with IP address.
* Card numbers and CVV are never stored (only card type, brand and last 4 digits). The payment gateway is a dummy; test card `4242 4242 4242 4242`.
* Uploads: extension + size (3 MB) + file-signature checks, random file names, SVG uploads refused.
* About-page content is HTML written by admins only (rendered unescaped by design).

## 6. E-mail
Invitations and query replies use SMTP settings in `appsettings.json` (`Smtp` section).
With no SMTP host configured (default), messages are written as `.html` files to
`src/GiveAid.Web/App_Data/outbox/` so the workflow can be demonstrated without a mail server.

## 6a. Performance notes
Pages do very few database queries: the navbar menu is cached for 5 minutes, the signed-in name and 2FA flag travel inside the login cookie, and the
"account still active?" check is cached for 30 seconds. Any request slower than 0.8 s is written to the Visual Studio **Output** window
("Slow request: GET /... took N ms") so you can see exactly which page is slow. jQuery and the Bootstrap JavaScript are served locally from `wwwroot/lib`;
Google Fonts and Bootstrap Icons load without blocking the page. For the fastest start in Visual Studio use **Debug > Start Without Debugging (Ctrl+F5)**.

## 6b. Troubleshooting
**"Connection Timeout Expired ... post-login phase" when the site starts (DbSeeder / EnsureCreated)**
SQL Server Express is slow on its very first connection or while it creates the database (cold start, Windows Defender scanning the new `.mdf`).
The app now waits up to 120 s per connection, retries 5 times (watch the Output window: "SQL Server is not ready yet ... retrying") and turns off
Express' `AUTO_CLOSE`. If it still fails:
1. Stop debugging (Shift+F5) and make sure no other `GiveAid.Web.exe` is running (Task Manager).
2. Open `services.msc` and check that **SQL Server (SQLEXPRESS)** is *Running* (start it if not).
3. In SSMS connect to `.\SQLEXPRESS`, open `database/reset-EProjectDb.sql` and run it (drops a half-created `EProjectDb`).
4. Press F5 again - the database is recreated and seeded automatically.
5. Optional: exclude the SQL `DATA` folder (e.g. `C:\Program Files\Microsoft SQL Server\MSSQL16.SQLEXPRESS\MSSQL\DATA`) from Windows Defender real-time scanning.

## 7. External resources
Bootstrap 5, Bootstrap Icons, jQuery validation, Chart.js and Google Fonts load from CDNs, so
the first run needs internet access. Logos and gallery pictures are local SVG files.
