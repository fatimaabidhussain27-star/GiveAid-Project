# Give-AID - Project Documentation

## 1. Problem definition
Give-AID is an NGO website that brings many NGOs together to raise funds for the needy. It must show
upcoming/conducted programmes, allow new NGOs to be added, and let users pay by selecting a cause.
It was established with contributions from major companies (shown as partners).

## 2. Customer requirement specification (summary)
**Admin:** manage causes & amount ranges, partners (logos), About-us sub pages, Help Centre, contact
details, members (view), associated NGOs, programmes, gallery, queries (reply).
**User:** register (personal + professional data), log in, donate by cause with card validation,
invite friends by e-mail, raise queries, express interest in upcoming programmes.
**General:** menus Home / Donate / Help Centre / About us / Our Partners / REGISTER; uniform navigation; no empty layout.

## 3. E-R diagram
```mermaid
erDiagram
    ApplicationUser ||--o{ Donation : makes
    DonationCause ||--o{ Donation : receives
    ApplicationUser ||--o{ ProgrammeInterest : shows
    Programme ||--o{ ProgrammeInterest : attracts
    Ngo ||--o{ Programme : organises
    Programme ||--o{ GalleryImage : "has photos"
    ApplicationUser ||--o{ Invitation : sends
    ApplicationUser ||--o{ ContactQuery : raises
    ApplicationUser { string Id PK  string FullName  string Email  string Profession  string Organization  string City  bool IsActive }
    DonationCause { int Id PK  string Name  string IconClass  bool IsActive }
    DonationAmountOption { int Id PK  string Label  decimal MinAmount  decimal MaxAmount }
    Donation { int Id PK  string UserId FK  int CauseId FK  decimal Amount  string CardType  string CardLast4  string TransactionRef  string Status  datetime DonatedOn }
    Partner { int Id PK  string Name  string LogoPath }
    Ngo { int Id PK  string Name  string FocusArea  string City }
    Programme { int Id PK  string Title  string Category  date StartDate  int NgoId FK }
    ProgrammeInterest { int Id PK  int ProgrammeId FK  string UserId FK }
    GalleryImage { int Id PK  string Title  string ImagePath  int ProgrammeId FK }
    AboutPage { int Id PK  string Slug  string Title  string Content }
    HelpCentreItem { int Id PK  string Question  string Answer }
    ContactQuery { int Id PK  string UserId FK  string Subject  string Status  string Reply }
    Invitation { int Id PK  string UserId FK  string FriendEmail }
    SiteSetting { string Key PK  string Value }
```
ASP.NET Identity also creates `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, etc.

## 4. Key algorithms
**Donation (DonateController.Index POST)**
1. Require authenticated member; validate model.
2. Cause must exist and be active.
3. If an amount range is selected, `Min <= amount <= Max` (Max may be null = no cap).
4. Strip spaces from card number; **Luhn** check (length 13-19); detect brand from prefix.
5. Expiry must be `MM/YY` and not in the past; CVV 3 digits (4 for American Express).
6. On any error: clear card number/CVV, redisplay form.
7. Create `Donation` with unique reference `GA-yyMMdd-xxxxx`, store only the last 4 digits, status Success; redirect to receipt.

**Luhn:** from the right, double every second digit (subtract 9 if > 9), sum all digits, valid if sum mod 10 = 0.

**Query reply:** admin submits reply -> save reply text, `Status = Replied`, timestamp, admin name -> e-mail to the sender.

**Invite friends:** split input on `, ; space newline`, de-duplicate, max 10, validate each address, send e-mail, store `Invitation` rows.

**Image upload:** check extension whitelist, size <= 3 MB, magic-byte signature, save under `wwwroot/uploads/<folder>/<guid>.<ext>`.

## 5. GUI standards
* Palette: Primary Green `#10B981`, Dark Blue `#0F4C81`, Accent Blue `#3B82F6`, Light Green `#E8F7F3`, Light Gray `#F8FAFC`, Dark Text `#1F2937`, Medium Gray `#6B7280`; fonts Playfair Display (headings) / Inter (body).
* Rounded cards (18px), soft shadows, pill buttons; same navbar and footer on all public pages.
* Every page has a page header with breadcrumb; forms use labels above inputs with inline validation messages.
* Responsive grid (Bootstrap 5): mobile menu, stacked cards; Admin sidebar collapses on small screens.
* Feedback: dismissible success/error alerts after every action; confirm dialogs on delete.

## 6. Interface design (routes)
Public: `/`, `/Donate`, `/Help`, `/About`, `/About/Page/{slug}`, `/Partners`, `/Programmes`, `/Programmes/Details/{id}`, `/Gallery`, `/Ngos`, `/Contact`, `/Account/Register`, `/Account/Login`.
Member: `/Member`, `/Member/Donations`, `/Member/Interests`, `/Member/Queries`, `/Member/RaiseQuery`, `/Member/Invite`, `/Member/Profile`, `/Member/ChangePassword`, `/Donate/Receipt/{id}`.
Admin: `/Admin` (Dashboard), `/Admin/Reports`, `/Admin/Donations`, `/Admin/Causes`, `/Admin/AmountOptions`, `/Admin/Members`, `/Admin/Queries`, `/Admin/Interests`, `/Admin/Ngos`, `/Admin/Programmes`, `/Admin/Gallery`, `/Admin/Partners`, `/Admin/AboutPages`, `/Admin/HelpCentre`, `/Admin/Settings`.

## 7. Unit testing checklist
| # | Test | Expected |
|---|------|----------|
| 1 | Register with valid data | Account created, signed in, dashboard shown |
| 2 | Register with existing e-mail | Error "account already exists" |
| 3 | Register with weak password | Validation message |
| 4 | Login wrong password x5 | Account locked 10 minutes |
| 5 | Visit /Admin as User / anonymous | Access denied / redirect to login |
| 6 | Donate: card 4242 4242 4242 4242, 12/30, 123 | Success, receipt, row in My Donations |
| 7 | Donate: invalid card number (1234...) | "Enter a valid card number." |
| 8 | Donate: expired date | "Enter a valid, unexpired date" |
| 9 | Donate: amount outside chosen range | Range error message |
| 10 | Donate while logged out | Prompt to log in; submit disabled |
| 11 | Admin adds cause / amount range | Appears in donation dropdowns |
| 12 | Admin edits About page | Public page shows new content |
| 13 | Admin adds partner with logo | Appears on /Partners |
| 14 | Admin uploads non-image renamed .jpg | Rejected "not a valid image" |
| 15 | Admin adds NGO and programme | Visible on public pages |
| 16 | Member clicks "I'm interested" twice | Second attempt refused |
| 17 | Contact form submit | Query appears in Admin > Queries |
| 18 | Admin replies to query | Status Replied; member sees reply; e-mail in outbox |
| 19 | Invite friends with bad address | Validation error naming address |
| 20 | Admin deactivates member | Member cannot log in |
| 21 | Admin exports donations CSV | File downloads with filtered rows |
| 22 | Delete cause that has donations | Deactivated instead of deleted |
| 23 | Admin edits a donation (amount / cause / status) | Saved; totals and reports update (only Success counts) |
| 24 | Admin deletes a donation | Removed from list, member page and totals |
| 25 | Admin edits a member (name, e-mail, phone, password) | Saved; member can log in with the new e-mail/password |
| 26 | Admin deletes a member | Member, donations, interests, invitations removed; queries kept |
| 27 | Admin tries to delete an admin / own account | Refused with a message |
| 28 | Register, then log in before confirming e-mail | Login refused; confirmation link works |
| 29 | Type /Admin while logged out or as a normal user | 404 page, no login form; admin logs in via Login page and lands on the dashboard |
| 30 | Login with correct password + wrong 2FA code x5 | Account locked 15 minutes |
| 31 | Use a recovery code | Login works once; code cannot be reused |
| 32 | Forgot password link used twice | Second use rejected |
| 33 | Weak password ("Password123!") on register | Rejected as too common |
| 34 | 11 rapid login attempts from one IP | HTTP 429 "Too many requests" |
| 35 | Admin > Security log | Shows logins, failures, admin edits with IP |
| 36 | Admin uploads a hero photo in Site settings | Home page hero shows the photo |

## 8. Final checklist
- [x] All menus present on every page
- [x] Admin & User modules with role authorization
- [x] Donation by amount and cause, card validation, receipt
- [x] Partners with logos, About us (7 pages), Contact, Help Centre
- [x] NGOs, Programmes (3 categories), Gallery, Interests
- [x] Queries and replies, invitations by e-mail
- [x] Reports and CSV export
- [x] Database + seed data, setup scripts, README
- [ ] Compile and run on a machine with the .NET 8 SDK (not possible where this was generated)
- [ ] Back up the project and database daily (specification standards plan)
