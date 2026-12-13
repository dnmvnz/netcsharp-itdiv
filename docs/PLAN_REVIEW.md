# PLAN_REVIEW — Binus Marketplace 2-round build plan

Reviewer pass over the 2-project / 2-round plan, checked against `BUILD_SPEC.md`
and the bootcamp PDF (pages 1–19). Findings only; no code written, nothing built.

**Verdict:** the plan is sound and compliant with the hard rules. It will not be
disqualified as written. The gaps are mostly *contract completeness* (fields the
UI reads that the endpoint list does not yet name) plus a few premises worth
pinning before Round 1 freezes the contract. Fix list is at the end, prioritized.

---

## 1. Does the backend contract cover every per-page UI rule (PDF p.3–19)?

Mostly yes. The plan's endpoint set maps cleanly to the pages. The misses are
**response fields**, not missing routes. Below, each row is a UI rule and whether
the contract already serves it.

| PDF rule (page) | Needs from API | In plan? |
|---|---|---|
| Login fail / 429 (p.3–4) | `POST /auth/login` → 401 / 429 | Yes |
| Register dup username / under-13 (p.5–6) | `POST /auth/register` → 400/409; API-side BOD check | Route yes; **under-13 + future-date server check not named** |
| Home IDR, max 30, exclude sold (p.7–8) | `GET /products?search=&page=` capped 30, sold excluded | Yes |
| Home "My Listings" with SOLD badge (p.7) | `GET /products/mine` incl. sold + a `status` field | Route yes; **needs `status` field in the DTO** |
| Bell dropdown: buyer name + preview + relative time (p.8) | `GET /notifications` with sender name, preview, `createdAt` | Route yes; **needs `senderName` + raw `createdAt` (not pre-formatted)** |
| Detail buyer: gallery (p.13a-b) | product DTO with ordered image URL list | **needs `images[]` ordered array, not one `imageUrl`** |
| Detail buyer: seller info "last active login" (p.13c) | seller block: avatar, name, `lastLoginAt` | Route yes; **`lastLoginAt` must be in the product/seller DTO** |
| Comment required/500/notify seller (p.13d-g) | `POST /products/{id}/comments` → also writes Notification | Yes (plan calls this out) |
| Detail seller: no seller card, Edit/Delete/Mark-sold (p.15) | `PUT`, `DELETE`, `POST /{id}/mark-sold` | Yes |
| Edit Product: manage photos, delete one, add one (p.16) | add/remove **individual** images on an existing product | **Gap: plan has `PUT /{id}` but no per-image delete/add contract** |
| Edit Profile required + avatar ≤2MB (p.19a) | `PUT /profile` + avatar upload ≤2MB jpg/png | Route yes; **avatar upload shape not pinned (field name, multipart vs base64)** |
| Change password isolated (p.19b-c) | `PUT /profile/password` separate from `PUT /profile` | Yes — two routes already isolate this; isolation is otherwise a WebClient concern |

**Endpoints / fields to ADD to the Round-1 contract:**

1. **Per-image edit on Edit Product.** The mockup has a red "X" per thumbnail and
   "+ Add Photo". A single `PUT /products/{id}` that replaces the whole product
   does not express "delete image #3, keep the rest". Add either
   `DELETE /api/v1/products/{id}/images/{imageId}` + `POST /api/v1/products/{id}/images`
   (multipart), **or** make `PUT /{id}` accept a `keepImageIds[]` list plus new
   files. Pick one and write it down — this is the single most likely Round-1/
   Round-2 round-trip.
2. **`status` on every product DTO** (`active`/`sold`) so My Listings can draw the
   SOLD badge without a second call.
3. **`images[]` ordered array** on the product-detail DTO (id + url + sortOrder),
   not a single image URL — the gallery and the Edit-Product delete-by-image both
   need image identity.
4. **`lastLoginAt`** surfaced in the detail DTO's seller block (p.13c). Keep it
   server-formatted-agnostic: return ISO timestamp, let the client render
   "last active …".
5. **Notification DTO fields:** `senderName`, `messagePreview`, `productId`,
   raw `createdAt` (ISO). The PDF says relative time is formatted **client-side**
   (p.8f), so the API must NOT pre-format it.
6. **Avatar upload contract** pinned now: route (reuse `PUT /profile` multipart vs
   a dedicated `POST /profile/avatar`), field name, ≤2MB, jpg/png, returns the new
   `avatarPath`/URL.
7. **Server-side BOD validation** on register (future date + under-13). PDF p.6i
   says *both* client and API block it; the plan only lists the route.

---

## 2. Wrong or risky premises

- **"Images as files" is NOT a risk or a rule break.** PDF p.2 explicitly allows
  *either* base64/byte-array in the DB *or* physical files in local storage. The
  plan's `wwwroot/uploads` choice is compliant. One real caveat: `wwwroot` belongs
  to the **API** project, and the API must serve those files (static files
  middleware or a `GET /uploads/...` passthrough) and return absolute/also-correct
  URLs. If uploads land under the WebClient's `wwwroot`, that is the WebClient
  holding data the API owns — architecturally wrong even if not a DB access. Keep
  uploads under the **API** and return API-hosted URLs.
- **LocalDB is Windows-only.** The host here is Windows, so fine for this build.
  But the plan says "schema.sql must also run on SQL Server" — LocalDB *is* SQL
  Server (same T-SQL dialect), so DDL/seed portability is a non-issue between
  LocalDB and full SQL Server. The real portability trap is the next point.
- **schema.sql vs EF Core migrations — pick ONE source of truth.** The plan ships
  *both* EF Core (which can create/migrate the schema) *and* a hand-written
  `schema.sql`. If EF migrations build the runtime DB while `schema.sql` is written
  separately, the two drift. Decide: EF Core `EnsureCreated`/migrations is the
  runtime truth, and `schema.sql` is **generated from the model** (e.g.
  `dotnet ef migrations script`) then hand-augmented with seed `INSERT`s — not
  authored independently. The PDF requires the `.sql` (DDL+DML) as a deliverable
  (p.2); it does not require it to be the runtime path.
- **JWT storage for a Razor Pages client.** This is the sharpest risk. Razor Pages
  renders server-side; a bearer token in `localStorage` is only reachable from
  JS `fetch`, and is XSS-exposed. Two clean options: (a) store the JWT in an
  **HttpOnly cookie** and have the WebClient server attach it to outbound API
  calls (safer, survives full-page Razor loads), or (b) keep it in `localStorage`
  and drive the whole UI through `fetch` (matches the SPA-grid and "logout clears
  browser storage" wording in the PDF, p.7c/p.9b). The PDF's own text ("hapus Auth
  Token dari penyimpanan peramban", SPA pagination) leans toward (b). Either works,
  but the plan must **choose** before Round 2, because it changes how every
  protected page authenticates.
- **Bruteforce 429 is marked "Opsional" (p.4g).** Plan treats it as required —
  harmless to keep, just know it is not a disqualifier if descoped. Also pin the
  counter's reset window and whether it's per-account or per-IP (per-account per
  the PDF).
- **"Comments" vs "chat".** PDF p.1 says *chating dengan penjual*; pages 8/13 make
  it one-way comment + notification to seller, not a two-way thread. The plan's
  comment model is correct; do not over-build a chat system.

---

## 3. Items that hand work back and forth / split or merge

- **Biggest round-trip risk: image handling.** Create Listing (Round 2 UI) uploads
  multipart; Edit Product (Round 2 UI) deletes individual images; the API (Round 1)
  owns both. If the per-image contract (finding #1/#3) is not fixed in Round 1, the
  WebClient will discover it needs routes that don't exist and bounce work back.
  **Fix: freeze the full image contract in Round 1, including edit-time per-image
  add/delete.**
- **Relative-time formatting** could bounce if it's unclear who formats. Settle it
  in Round 1: **API returns ISO `createdAt`, client formats** (PDF p.8f). Put this
  in the contract doc so Round 2 doesn't ask for a formatted string.
- **DTO shape ownership.** The whole point of the sequential split is that Round 1
  freezes DTOs. Make Round 1 emit a short **contract doc** (or the Swagger/OpenAPI
  JSON) listing every response DTO with field names and types. Without that
  artifact, Round 2 reverse-engineers the contract from code and the rounds couple.
- **Nothing needs merging.** The 2-project, 2-round split is correct and matches the
  PDF's Separation-of-Concerns requirement. Do not collapse them.

---

## 4. Disqualification gaps (per PDF p.2 "Peringatan Penting")

The PDF names three disqualifiers: direct DB access from WebClient, rule breaks,
plagiarism. Mapped to the plan:

- **WebClient touching the DB — OK by design**, but enforce it concretely: the
  WebClient project must have **no** EF Core package reference, **no** connection
  string, and **no** `DbContext`. Add that as a build-time check so a stray
  reference can't sneak in. This is the #1 disqualifier to guard.
- **Bootstrap forbidden — OK**, plan says hand-written CSS. Guard: no Bootstrap
  CDN link, no `bootstrap.*` in `wwwroot/lib`, no `npm`/LibMan pull of it. Also
  avoid Razor's default scaffold templates that ship Bootstrap markup.
- **Endpoint versioning `/api/v1/...` — OK**, plan uses it. Make sure *every* route
  carries `v1`, including auth, profile, and the image sub-routes — a single
  un-versioned route is a rule break.
- **Deliverables completeness (p.2):** frontend folder, backend folder,
  `schema.sql` (DDL+DML seed), ERD doc, plus `appsettings.json`, `.sln`, `.csproj`,
  and the image asset folder must all be present. The plan covers `schema.sql` +
  `docs/ERD.md`; make sure seed data actually inserts (users, products with images,
  comments, notifications) so the app is testable on first run.

No disqualifier is triggered by the plan as written. The file-based image choice,
Razor Pages, and LocalDB are all explicitly allowed.

---

## 5. Concrete fixes, prioritized

**P0 — freeze before Round 1 contract is final (these cause Round-1↔2 rework):**
1. Pin the **full image contract**: product DTO carries ordered `images[]`
   (id+url+sortOrder); add per-image `POST`/`DELETE` (or `keepImageIds[]` on PUT)
   for Edit Product.
2. Add `status` to product DTOs; confirm `GET /products` excludes `sold` and
   `GET /products/mine` includes it.
3. Decide **JWT storage** (HttpOnly cookie vs localStorage+fetch) — it dictates how
   Round-2 pages authenticate.
4. Decide **schema.sql vs EF migrations** source-of-truth; generate the DDL from the
   model, hand-add seed INSERTs.

**P1 — contract fields the UI reads:**
5. `lastLoginAt` in seller block; `senderName`+`messagePreview`+raw `createdAt` in
   notifications (client formats relative time).
6. Avatar upload route/shape pinned (≤2MB, jpg/png, returns URL).
7. Server-side register validation: dup username (400/409), future/under-13 BOD.

**P2 — guards against the disqualifiers:**
8. WebClient has no EF Core ref, no connection string, no DbContext (enforce).
9. No Bootstrap anywhere (CDN, lib folder, scaffold templates).
10. Every route versioned `/api/v1/...`, image sub-routes included.
11. Uploads folder lives under the **API** project; API serves the files.

**P3 — nice to pin, low risk:**
12. Bruteforce 429 is optional per PDF; if kept, pin per-account counter + reset
    window.
13. Round 1 emits an OpenAPI/Swagger JSON or a one-page DTO contract doc as the
    Round-2 handoff artifact.

---

*Checked against: `BUILD_SPEC.md` and the 19-page bootcamp PDF. The 9 mockup PNGs
were not opened pixel-by-pixel in this pass; findings rest on the PDF's written
per-page rules and the spec's mockup summaries, which agree. If a mockup shows a
field not named in either, that would be an additional contract item.*
