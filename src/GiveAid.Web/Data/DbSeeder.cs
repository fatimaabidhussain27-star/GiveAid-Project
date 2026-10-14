using GiveAid.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Data;

/// <summary>
/// Creates/migrates the database and inserts roles, the admin account and sample content.
/// Every block only runs when its table is empty, so restarting the app never duplicates data.
/// </summary>
public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
    public const string AdminEmail = "admin@giveaid.org";
    public const string AdminPassword = "Secure#Giv3Aid26";
    public const string DemoUserEmail = "user@giveaid.org";
    public const string DemoUserPassword = "Donor#Hope2026!";

    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        // SQL Server Express can be slow on its first connection (cold start, database creation, antivirus scanning
        // the new .mdf file). Retry a few times before giving up so a single timeout does not stop the site.
        const int maxAttempts = 5;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await EnsureDatabaseAsync(db);
                break;
            }
            catch (SqlException ex) when (attempt < maxAttempts)
            {
                log.LogWarning("SQL Server is not ready yet ({Message}). Attempt {Attempt}/{Max} - retrying in 5 seconds...",
                    ex.Message.Split('.')[0], attempt, maxAttempts);
                SqlConnection.ClearAllPools();
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Could not connect to / create the database. Check the connection string in appsettings.json and that SQL Server Express (.\\SQLEXPRESS) is running. See README > Troubleshooting.");
                throw;
            }
        }

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        // ---- Roles ----
        foreach (var role in new[] { AdminRole, UserRole })
            if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

        // ---- Users ----
        await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "Site Administrator", AdminRole, "Karachi", "Administrator", "Give-AID", "+92 21 111 000 111");
        var demo = await EnsureUserAsync(userManager, DemoUserEmail, DemoUserPassword, "Ayesha Khan", UserRole, "Karachi", "Software Engineer", "Northwind Tech", "+92 300 1234567");
        var m2 = await EnsureUserAsync(userManager, "bilal@giveaid.org", "Demo#Member2026", "Bilal Ahmed", UserRole, "Lahore", "Chartered Accountant", "Ahmed & Co.", "+92 301 2345678");
        var m3 = await EnsureUserAsync(userManager, "sara@giveaid.org", "Demo#Member2026", "Sara Malik", UserRole, "Islamabad", "Teacher", "City School", "+92 302 3456789");
        var m4 = await EnsureUserAsync(userManager, "omar@giveaid.org", "Demo#Member2026", "Omar Siddiqui", UserRole, "Karachi", "Business Owner", "Siddiqui Traders", "+92 303 4567890");

        // ---- Site settings ----
        if (!await db.SiteSettings.AnyAsync())
        {
            var s = new Dictionary<string, string>
            {
                ["SiteName"] = "Give-AID",
                ["Tagline"] = "Together we can change lives - one donation at a time.",
                ["Phone"] = "+92 21 111 000 111",
                ["Email"] = "help@giveaid.org",
                ["Address"] = "12 Welfare Avenue, Clifton, Karachi, Pakistan",
                ["WorkingHours"] = "Mon - Sat, 9:00 AM - 6:00 PM",
                ["Facebook"] = "https://www.facebook.com/",
                ["Twitter"] = "https://x.com/",
                ["Instagram"] = "https://www.instagram.com/",
                ["YouTube"] = "https://www.youtube.com/",
                ["DonationNote"] = "Your donation is routed to the cause you select. All transactions are recorded and a receipt is issued instantly.",
                ["FooterText"] = "Give-AID brings NGOs, companies and generous people together to raise funds for the needy."
            };
            db.SiteSettings.AddRange(s.Select(kv => new SiteSetting { Key = kv.Key, Value = kv.Value }));
            await db.SaveChangesAsync();
        }

        // ---- Donation causes (as shown in the specification snapshot) ----
        if (!await db.Causes.AnyAsync())
        {
            db.Causes.AddRange(
                new DonationCause { Name = "Children", IconClass = "bi-balloon-heart", SortOrder = 1, Description = "Nutrition, shelter, protection and joyful childhoods for children in need." },
                new DonationCause { Name = "Disabled", IconClass = "bi-universal-access", SortOrder = 2, Description = "Assistive devices, therapy and inclusion programmes for persons with disabilities." },
                new DonationCause { Name = "Education", IconClass = "bi-mortarboard", SortOrder = 3, Description = "Scholarships, school supplies and learning centres for underprivileged students." },
                new DonationCause { Name = "Elderly", IconClass = "bi-people", SortOrder = 4, Description = "Care, medicines and companionship for senior citizens." },
                new DonationCause { Name = "Employment", IconClass = "bi-briefcase", SortOrder = 5, Description = "Skills training and job placement for unemployed adults." },
                new DonationCause { Name = "Environment", IconClass = "bi-tree", SortOrder = 6, Description = "Tree plantation, clean water and sustainable communities." },
                new DonationCause { Name = "Health", IconClass = "bi-heart-pulse", SortOrder = 7, Description = "Free medical camps, surgeries and medicines for families without access to care." },
                new DonationCause { Name = "Women", IconClass = "bi-gender-female", SortOrder = 8, Description = "Safety, livelihood and education programmes empowering women." },
                new DonationCause { Name = "Youth", IconClass = "bi-lightning-charge", SortOrder = 9, Description = "Mentorship, sports and leadership opportunities for young people." });
            await db.SaveChangesAsync();
        }

        // ---- Amount ranges ("by amount" dropdown) ----
        if (!await db.AmountOptions.AnyAsync())
        {
            db.AmountOptions.AddRange(
                new DonationAmountOption { Label = "Rs. 100 - 500", MinAmount = 100, MaxAmount = 500, SortOrder = 1 },
                new DonationAmountOption { Label = "Rs. 501 - 1,500", MinAmount = 501, MaxAmount = 1500, SortOrder = 2 },
                new DonationAmountOption { Label = "Rs. 1,501 - 5,000", MinAmount = 1501, MaxAmount = 5000, SortOrder = 3 },
                new DonationAmountOption { Label = "Rs. 5,001 - 10,000", MinAmount = 5001, MaxAmount = 10000, SortOrder = 4 },
                new DonationAmountOption { Label = "Rs. 10,001 and above", MinAmount = 10001, MaxAmount = null, SortOrder = 5 });
            await db.SaveChangesAsync();
        }

        // ---- About us sub pages (all editable from the Admin Panel) ----
        if (!await db.AboutPages.AnyAsync())
        {
            db.AboutPages.AddRange(
                new AboutPage { Slug = "what-we-do", Title = "What we do", IconClass = "bi-hand-thumbs-up", SortOrder = 1,
                    Summary = "We connect NGOs, companies and individuals to fund welfare programmes.",
                    Content = "<p>Give-AID is a non-governmental organization platform that brings many NGOs together under one roof. We organise welfare activities, raise funds and make sure every rupee reaches the cause it was meant for.</p><ul><li>Fund-raising campaigns for children, education, health, women, youth, the elderly and persons with disabilities</li><li>Transparent donation tracking with instant receipts</li><li>Programmes in education, health care and support for privileged (specially challenged) children</li><li>A growing network of partner NGOs and corporate supporters</li></ul>" },
                new AboutPage { Slug = "our-mission", Title = "Our mission", IconClass = "bi-bullseye", SortOrder = 2,
                    Summary = "To help the needy by making giving simple, trusted and impactful.",
                    Content = "<p>Our mission is to <strong>help the needy</strong> by building a trusted bridge between donors and welfare programmes.</p><p>We believe that nobody should be denied education, health care, dignity or opportunity because of their circumstances. By pooling the strength of many NGOs and companies, we can reach further than any single organisation could alone.</p>" },
                new AboutPage { Slug = "our-team", Title = "Our team", IconClass = "bi-people-fill", SortOrder = 3,
                    Summary = "Volunteers, professionals and community leaders working together.",
                    Content = "<p>Give-AID is run by a committed team of volunteers, social workers, accountants, teachers and technologists. Our governing board oversees every campaign and reviews our accounts regularly.</p><div class='team-grid'><div class='team-card'><img src='/images/team/t1.svg' alt='Founder' /><b>Dr. Sana Rahim</b><small>Founder &amp; Chair</small></div><div class='team-card'><img src='/images/team/t2.svg' alt='Programme Director' /><b>Imran Ali</b><small>Programme Director</small></div><div class='team-card'><img src='/images/team/t3.svg' alt='Partnerships' /><b>Hina Yousuf</b><small>Head of Partnerships</small></div><div class='team-card'><img src='/images/team/t4.svg' alt='Finance' /><b>Zain Abbas</b><small>Finance &amp; Transparency</small></div></div><p><em>Sample team shown for demonstration - the administrator can edit this page (and replace the pictures) from the Admin Panel.</em></p>" },
                new AboutPage { Slug = "career-with-us", Title = "Career with us", IconClass = "bi-briefcase-fill", SortOrder = 4,
                    Summary = "Build a meaningful career in the social sector.",
                    Content = "<p>We are always looking for passionate people: programme coordinators, fund-raisers, field volunteers, finance staff and developers.</p><p>Send your CV with the subject <strong>Career</strong> through our Contact Us page and our team will get back to you when a suitable position opens.</p>" },
                new AboutPage { Slug = "our-achievements", Title = "Our achievements", IconClass = "bi-trophy", SortOrder = 5,
                    Summary = "Milestones made possible by our donors and partners.",
                    Content = "<p>Thanks to our donors, volunteers and partner NGOs we have been able to run education drives, free medical camps and special programmes for privileged children.</p><p><em>Sample content - update this page with your real milestones and figures.</em></p>" },
                new AboutPage { Slug = "our-supporters", Title = "Our supporters", IconClass = "bi-award", SortOrder = 6,
                    Summary = "The companies and individuals who make our work possible.",
                    Content = "<p>Give-AID has been established with the help of the contributions of many major companies. We are deeply grateful to our corporate partners and to every individual donor who stands with us.</p><p>See the <a href='/Partners'>Our Partners</a> page for the companies associated with the organisation.</p>" },
                new AboutPage { Slug = "read-about-us", Title = "Read about us", IconClass = "bi-journal-text", SortOrder = 7,
                    Summary = "Our story, values and the way we work.",
                    Content = "<p>Give-AID started with a simple idea: giving should be easy, transparent and rewarding. Today it is a platform where NGOs list their programmes, donors pick the cause they care about, and everyone can see where the help goes.</p><h5>Our values</h5><ul><li><strong>Transparency</strong> - every transaction is recorded.</li><li><strong>Dignity</strong> - we serve people with respect.</li><li><strong>Community</strong> - big change begins with many small hands.</li></ul>" });
            await db.SaveChangesAsync();
        }

        // ---- Partners (fictional companies; logos are local SVG files) ----
        if (!await db.Partners.AnyAsync())
        {
            var names = new[]
            {
                ("Aurora Technologies", "Technology partner supporting our digital platform."),
                ("BlueWave Foods", "Food-drive and nutrition programme sponsor."),
                ("Crescent Bank", "Banking and payments partner."),
                ("Delta Pharma", "Medicines and health-camp supporter."),
                ("EverGreen Energy", "Sponsor of our environment initiatives."),
                ("Falcon Logistics", "Free logistics for relief material."),
                ("Horizon Textiles", "Clothing and winter-drive donor."),
                ("Indus Learning", "Education and scholarship partner.")
            };
            int i = 1;
            foreach (var (n, d) in names)
                db.Partners.Add(new Partner { Name = n, Description = d, LogoPath = $"/images/partners/p{i}.svg", WebsiteUrl = "https://example.com", SortOrder = i++ });
            await db.SaveChangesAsync();
        }

        // ---- Associated NGOs ----
        if (!await db.Ngos.AnyAsync())
        {
            db.Ngos.AddRange(
                new Ngo { Name = "Hope Children Foundation", FocusArea = "Children", City = "Karachi", Address = "45 Garden Road", Phone = "+92 21 3456 7001", Email = "info@hopechildren.example", LogoPath = "/images/ngos/n1.svg", Description = "Runs shelters, nutrition programmes and schools for street children." },
                new Ngo { Name = "Shifa Health Trust", FocusArea = "Health", City = "Lahore", Address = "8 Canal View", Phone = "+92 42 3567 8002", Email = "care@shifatrust.example", LogoPath = "/images/ngos/n2.svg", Description = "Organises free medical camps and subsidised surgeries across the country." },
                new Ngo { Name = "Roshni Education Society", FocusArea = "Education", City = "Islamabad", Address = "21 F-8 Markaz", Phone = "+92 51 2345 6003", Email = "hello@roshni.example", LogoPath = "/images/ngos/n3.svg", Description = "Operates community learning centres and awards scholarships to talented students." },
                new Ngo { Name = "Sahara Elder Care", FocusArea = "Elderly", City = "Karachi", Address = "9 Bahadurabad", Phone = "+92 21 3412 3004", Email = "support@saharaelder.example", LogoPath = "/images/ngos/n4.svg", Description = "Provides day-care, medicines and companionship to senior citizens." },
                new Ngo { Name = "Pehchan Women Network", FocusArea = "Women", City = "Peshawar", Address = "3 University Town", Phone = "+92 91 5678 9005", Email = "team@pehchan.example", LogoPath = "/images/ngos/n5.svg", Description = "Skills training and micro-enterprise support for women." });
            await db.SaveChangesAsync();
        }

        // ---- Programmes ----
        if (!await db.Programmes.AnyAsync())
        {
            var ngos = await db.Ngos.OrderBy(n => n.Id).ToListAsync();
            var today = DateTime.Today;
            db.Programmes.AddRange(
                new Programme { Title = "Back-to-School Drive", Category = "Education", Summary = "School bags, uniforms and fees for 500 children.", Description = "Help us send 500 underprivileged children back to school with new bags, uniforms, books and a year of paid fees. Volunteers are needed for kit packing and distribution.", Location = "Karachi", StartDate = today.AddDays(12), EndDate = today.AddDays(14), ImagePath = "/images/programmes/pr1.jpg", NgoId = ngos[2].Id },
                new Programme { Title = "Free Medical Camp", Category = "Health Care", Summary = "Doctors, tests and medicines - completely free.", Description = "A two-day camp offering general check-ups, eye and dental screening, lab tests and free medicines. Doctors and paramedics can volunteer to take part.", Location = "Lahore", StartDate = today.AddDays(20), EndDate = today.AddDays(21), ImagePath = "/images/programmes/pr2.jpg", NgoId = ngos[1].Id },
                new Programme { Title = "Special Smiles Day", Category = "Privileged Children", Summary = "A fun-filled day for specially challenged children.", Description = "Games, art, music and therapy sessions designed for specially challenged children and their families, with gifts for every child.", Location = "Islamabad", StartDate = today.AddDays(28), EndDate = today.AddDays(28), ImagePath = "/images/programmes/pr3.jpg", NgoId = ngos[0].Id },
                new Programme { Title = "Community Learning Centres", Category = "Education", Summary = "Evening classes for out-of-school children.", Description = "We are opening five new learning centres offering literacy and numeracy classes. Teachers and tutors are warmly invited to volunteer.", Location = "Peshawar", StartDate = today.AddDays(35), EndDate = null, ImagePath = "/images/programmes/pr4.jpg", NgoId = ngos[2].Id },
                new Programme { Title = "Winter Health Outreach", Category = "Health Care", Summary = "Warm clothes and health kits for families.", Description = "Distribution of blankets, warm clothing and hygiene kits together with basic health screening in remote communities.", Location = "Gilgit", StartDate = today.AddDays(48), EndDate = today.AddDays(50), ImagePath = "/images/programmes/pr5.jpg", NgoId = ngos[3].Id },
                new Programme { Title = "Inclusive Sports Festival", Category = "Privileged Children", Summary = "Sports and games for children of all abilities.", Description = "An inclusive sports festival where specially challenged children compete, play and celebrate together.", Location = "Karachi", StartDate = today.AddDays(60), EndDate = today.AddDays(60), ImagePath = "/images/programmes/pr6.jpg", NgoId = ngos[0].Id });
            await db.SaveChangesAsync();
        }

        // ---- Gallery ----
        if (!await db.GalleryImages.AnyAsync())
        {
            var titles = new[] { "School kit distribution", "Free eye camp", "Classroom of hope", "Community kitchen", "Tree plantation drive", "Elderly care visit", "Women skills workshop", "Youth sports day" };
            for (int i = 0; i < titles.Length; i++)
                db.GalleryImages.Add(new GalleryImage { Title = titles[i], ImagePath = $"/images/gallery/g{i + 1}.jpg", UploadedOn = DateTime.Now.AddDays(-i * 3) });
            await db.SaveChangesAsync();
        }

        // ---- Help Centre ----
        if (!await db.HelpItems.AnyAsync())
        {
            db.HelpItems.AddRange(
                new HelpCentreItem { Category = "Donating", SortOrder = 1, Question = "How do I make a donation?", Answer = "Register or log in, open the Donate page, choose an amount range and a cause, enter the exact amount and your card details, and confirm. A receipt is shown immediately and kept in your account." },
                new HelpCentreItem { Category = "Donating", SortOrder = 2, Question = "Is my card information safe?", Answer = "Card numbers are validated when you pay but they are never stored. Only the card type and the last four digits are kept on your receipt. (Note: this project uses a dummy payment gateway.)" },
                new HelpCentreItem { Category = "Donating", SortOrder = 3, Question = "Can I choose where my money goes?", Answer = "Yes. Select a cause such as Children, Disabled, Education, Elderly, Employment, Environment, Health, Women or Youth and your donation is recorded against it." },
                new HelpCentreItem { Category = "Account", SortOrder = 4, Question = "How do I register?", Answer = "Click REGISTER in the menu and fill in your personal and professional details. You can start donating straight away." },
                new HelpCentreItem { Category = "Account", SortOrder = 5, Question = "I forgot my password. What should I do?", Answer = "Raise a query from the Contact Us page and our team will help you regain access. You can change your password any time from My Account." },
                new HelpCentreItem { Category = "Programmes", SortOrder = 6, Question = "How can I take part in an upcoming programme?", Answer = "Open Programmes, pick an event and press 'I'm interested'. The NGO team will contact you." },
                new HelpCentreItem { Category = "Programmes", SortOrder = 7, Question = "Can I invite my friends to join the cause?", Answer = "Yes. After logging in open My Account > Invite Friends and send an invitation e-mail to one or more friends." },
                new HelpCentreItem { Category = "Support", SortOrder = 8, Question = "How long does it take to get a reply to my query?", Answer = "Our team normally replies within two working days. You can follow the reply in My Account > My Queries." });
            await db.SaveChangesAsync();
        }

        // ---- Sample query with reply ----
        if (!await db.Queries.AnyAsync())
        {
            db.Queries.AddRange(
                new ContactQuery { UserId = demo.Id, Name = demo.FullName, Email = demo.Email!, Subject = "Volunteering at the medical camp", Message = "I am a software engineer with first-aid training. Can I volunteer at the Lahore medical camp?", Status = "Replied", Reply = "Thank you, Ayesha! Please press 'I'm interested' on the Free Medical Camp page and our coordinator will contact you.", RepliedOn = DateTime.Now.AddDays(-2), RepliedBy = "Site Administrator", CreatedOn = DateTime.Now.AddDays(-3) },
                new ContactQuery { Name = "Imran Qureshi", Email = "imran@example.com", Subject = "Corporate sponsorship", Message = "Our company would like to sponsor a programme. Who should we talk to?", Status = "Open", CreatedOn = DateTime.Now.AddDays(-1) });
            await db.SaveChangesAsync();
        }

        // ---- Sample donations so dashboard and reports have data ----
        if (!await db.Donations.AnyAsync())
        {
            var causes = await db.Causes.OrderBy(c => c.SortOrder).ToListAsync();
            var members = new[] { demo, m2, m3, m4 };
            var amounts = new[] { 250m, 500m, 1000m, 1500m, 2500m, 5000m, 7500m, 10000m };
            var rnd = new Random(2024);
            for (int i = 1; i <= 28; i++)
            {
                var member = members[rnd.Next(members.Length)];
                var cause = causes[rnd.Next(causes.Count)];
                var debit = rnd.Next(2) == 0;
                db.Donations.Add(new Donation
                {
                    UserId = member.Id,
                    CauseId = cause.Id,
                    Amount = amounts[rnd.Next(amounts.Length)],
                    CardType = debit ? "Debit Card" : "Credit Card",
                    CardBrand = debit ? "MasterCard" : "Visa",
                    CardHolderName = member.FullName.ToUpperInvariant(),
                    CardLast4 = rnd.Next(1000, 9999).ToString(),
                    TransactionRef = $"GA-DEMO-{i:0000}",
                    Status = "Success",
                    Message = i % 5 == 0 ? "Happy to help!" : null,
                    DonatedOn = DateTime.Now.AddDays(-rnd.Next(1, 170)).AddMinutes(-rnd.Next(0, 1000))
                });
            }
            await db.SaveChangesAsync();
        }

        // ---- Upgrade older databases: the sample programmes / gallery now use real photos (.jpg) instead of illustrations (.svg) ----
        var oldProgrammes = await db.Programmes.Where(p => p.ImagePath != null && p.ImagePath.StartsWith("/images/programmes/pr") && p.ImagePath.EndsWith(".svg")).ToListAsync();
        foreach (var p in oldProgrammes) p.ImagePath = p.ImagePath!.Substring(0, p.ImagePath.Length - 4) + ".jpg";
        var oldGallery = await db.GalleryImages.Where(g => g.ImagePath.StartsWith("/images/gallery/g") && g.ImagePath.EndsWith(".svg")).ToListAsync();
        foreach (var g in oldGallery) g.ImagePath = g.ImagePath.Substring(0, g.ImagePath.Length - 4) + ".jpg";
        if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync();
    }

    /// <summary>Creates / migrates the schema and applies small Express-friendly settings.</summary>
    private static async Task EnsureDatabaseAsync(ApplicationDbContext db)
    {
        // Use migrations when they exist (dotnet ef migrations add ...), otherwise create the schema directly.
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else
        {
            await db.Database.EnsureCreatedAsync();
            // Databases created by an older version lack the AuditLogs table - add it when missing.
            await db.Database.ExecuteSqlRawAsync(@"IF OBJECT_ID(N'[AuditLogs]', N'U') IS NULL
CREATE TABLE [AuditLogs] ([Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY, [OccurredOn] datetime2 NOT NULL, [Action] nvarchar(60) NOT NULL,
[UserId] nvarchar(450) NULL, [UserName] nvarchar(150) NULL, [IpAddress] nvarchar(64) NULL, [UserAgent] nvarchar(300) NULL,
[Details] nvarchar(500) NULL, [Success] bit NOT NULL);");
        }

        // SQL Server Express creates databases with AUTO_CLOSE ON, which makes every first connection slow. Switch it off (best effort).
        try { await db.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET AUTO_CLOSE OFF;"); }
        catch (SqlException) { /* needs ALTER permission - not critical */ }
    }

    /// <summary>Creates a user (if missing) and puts it in the given role.</summary>
    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> um, string email, string password,
        string fullName, string role, string city, string profession, string organization, string phone)
    {
        var user = await um.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true, FullName = fullName, City = city,
            Profession = profession, Organization = organization, PhoneNumber = phone,
            RegisteredOn = DateTime.Now.AddDays(-30), IsActive = true
        };
        var result = await um.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException("Seeding user failed: " + string.Join("; ", result.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(user, role);
        return user;
    }
}
