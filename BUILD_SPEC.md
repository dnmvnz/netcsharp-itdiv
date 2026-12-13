# Binus Marketplace - Shared Build Spec (.NET 8 C#)

Source of truth: the IT Bootcamp PDF and 9 UI mockup images.
PDF text (full) is at: C:\Users\salvi\.kiro\crew\uploads\924c360fabf24e41bbae2e35865f3f2d_BinusMarketPlace_ITBootcamp_Advance_2027.pdf
Mockup images (open them):
  Login:            C:\Users\salvi\.kiro\crew\uploads\f02aa3b4b178402c9560d8023f13f838_pasted-image-20261213-154245234.png
  Register:         C:\Users\salvi\.kiro\crew\uploads\a4ae144df4f3433ab60dc429db938580_pasted-image-20261213-154303562.png
  Home:             C:\Users\salvi\.kiro\crew\uploads\0649296d7f784e5590904f36909ddee2_pasted-image-20261213-154314567.png
  Notifications:    C:\Users\salvi\.kiro\crew\uploads\fc3dded528be45b0b61ced9971e60f94_pasted-image-20261213-154321999.png
  Profile dropdown: C:\Users\salvi\.kiro\crew\uploads\5fca7e253e8844b0b1fdffa89da6f698_pasted-image-20261213-154330105.png
  Create Listing:   C:\Users\salvi\.kiro\crew\uploads\ac61c43523d34e41a1b2d7319ed8a205_pasted-image-20261213-154335123.png
  Detail (buyer):   C:\Users\salvi\.kiro\crew\uploads\7deeb3bcd3954977bcfc09cc46c02fe6_pasted-image-20261213-154341378.png
  Detail (seller):  C:\Users\salvi\.kiro\crew\uploads\c9bc22d54cab4d1889d127f82b387c84_pasted-image-20261213-154348788.png
  Edit Product:     C:\Users\salvi\.kiro\crew\uploads\38f6848b655743bcb11f1624f8b20ffe_pasted-image-20261213-154356453.png
  Edit Profile:     C:\Users\salvi\.kiro\crew\uploads\747f9bfb72514f6884a0ac5674a672f7_pasted-image-20261213-154403040.png

## Hard technical rules (PDF)
- Platform: ASP.NET Core C# on .NET 8. TWO projects: WebClient (UI) + Backend API. Separation of Concerns.
- WebClient = consumer only. NO direct DB access from WebClient. ALL data via HTTP to the API. Violating this = disqualification.
- Frontend: ASP.NET Core Razor Pages. CSS framework Bootstrap is FORBIDDEN. Use custom CSS matching the mockups (purple #7c5cd6-ish / white, BM logo).
- Backend: ASP.NET Core API (.NET 8), EF Core as ORM.
- JSON comms. Endpoint versioning: /api/v1/...  (e.g. /api/v1/products).
- Images: store as physical files in a local folder (wwwroot/uploads), API returns URLs. Allow .jpg/.jpeg/.png only.
- Error handling: informative UI popups (toast/alert) or inline label messages.
- Currency: format as Indonesian Rupiah (IDR) in all UI (id-ID culture).
- Auth: JWT bearer token. Protected endpoints + pages guarded against illegal access.

## Solution layout (agreed)
BinusMarketplace/
  BinusMarketplace.sln
  BinusMarketplace.Api/        (Backend API - controllers, EF Core, JWT)
  BinusMarketplace.WebClient/  (Razor Pages UI, custom CSS, JS fetch to API)
  database/schema.sql          (DDL + seed DML)
  docs/ERD.md (+ ERD.png if feasible)
  README.md

## Database (SQL Server LocalDB; schema.sql must also run on SQL Server)
Tables (design per features; adjust names consistently):
  Users(Id, Username UNIQUE, PasswordHash, FirstName, LastName, BirthDate, Gender, PhoneNumber, Address, AvatarPath, LastLoginAt, CreatedAt)
  Products(Id, SellerId FK Users, Name, Price DECIMAL(18,2), Description, Status ['active'|'sold'], CreatedAt)
  ProductImages(Id, ProductId FK, ImagePath, SortOrder)
  Comments(Id, ProductId FK, UserId FK, Body, CreatedAt)
  Notifications(Id, RecipientUserId FK, SenderUserId FK, ProductId FK, MessagePreview, CreatedAt, IsRead)
schema.sql: CREATE TABLE DDL + INSERT seed (a few users, products w/ images, comments, notifications) so the app is testable immediately.

## API endpoints (v1) - design to cover:
auth: POST /api/v1/auth/register, POST /api/v1/auth/login (returns JWT), brute-force -> 429 after 5 fails/account.
products: GET /api/v1/products?search=&page= (max 30, exclude sold for marketplace), GET /api/v1/products/{id},
  GET /api/v1/products/mine (seller's incl sold), POST (create, multipart images), PUT /{id}, DELETE /{id}, POST /{id}/mark-sold.
comments: GET /api/v1/products/{id}/comments, POST /api/v1/products/{id}/comments (also creates a Notification to the seller).
notifications: GET /api/v1/notifications (current user), relative timestamps formatted client-side.
profile: GET /api/v1/profile, PUT /api/v1/profile, PUT /api/v1/profile/password, avatar upload (<=2MB, jpg/png).
Return proper status codes: 400/409 username taken, 401 bad login, 429 bruteforce, 503/504 handled by client on upload timeout.

## Per-page UI rules - see PDF pages 3-19 for exact text. Key ones:
Login: invalid -> popup "Username atau password salah"; empty fields -> inline red below field (no popup); trim username client-side; password masked; Register btn = nav only (no validation); success -> redirect Home; 429 -> "Terlalu banyak percobaan, coba lagi nanti".
Register: BOD date picker mm/dd/yyyy; all required; password == re-type else inline "Kata sandi tidak cocok"; phone digits only; inline errors; masked passwords; success popup "Registrasi berhasil!"; username taken -> "Username telah digunakan, silakan pilih yang lain"; block future/under-13 BOD both client+API.
Home: IDR format client-side; empty search -> all, max 30; pagination = SPA grid reload (no full refresh); long titles ellipsis; broken image -> gray placeholder fallback; bell dropdown -> name + message preview + relative time ("2 mins ago"). Two sections: My Listings (own, shows SOLD badge) + Marketplace (others, excludes sold). "+ Create Listing" button.
Profile/Logout: hover highlight on Edit Profile / Logout; Logout clears token from browser storage -> redirect Login.
Create Listing: images min1 max10, .jpg/.jpeg/.png only; all fields required; price pure number >0; inline errors; upload timeout 503/504 -> "Koneksi terputus saat mengunggah, silakan coba lagi".
Detail (buyer): media gallery (big image + thumbnails, click thumb swaps main, no refresh); seller info box (avatar, name, last-active); comment input required, block empty/whitespace; max 500 chars; empty -> inline red "Komentar tidak boleh kosong"; posting comment triggers backend notification to seller.
Detail (seller): same layout but NO seller-info card; "Edit Product" -> routes to edit form w/ product id; Delete button; "Mark as Sold" -> status sold, shows SOLD in My Listings, removed from buyers' marketplace.
Edit Product: manage photos (thumbnails with red X delete, "+ Add Photo"); images min1 max10; price pure number no separators; description max 2000; name/price/desc required; save success -> custom UI popup (modal/toast), NOT window.alert.
Edit Profile & Change Password: First Name/Phone/Address required, phone digits only; avatar <=2MB jpg/png; password section: 3 fields required, new==confirm else inline "Sandi baru tidak cocok"; profile form and password form isolated (saving one does not validate the other); save success -> custom UI popup, not window.alert.

## Visual
Purple primary (~#7C5CD6 / #8B6FD9), light lavender page bg, white cards with soft shadow, rounded corners, BM square logo in header, pill-shaped search inputs. Match mockups. NO Bootstrap - hand-written CSS only.
