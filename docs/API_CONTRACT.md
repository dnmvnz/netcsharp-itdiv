# Binus Marketplace - API Contract (v1)

Base URL (dev): `http://localhost:5000` (HTTP) or `https://localhost:7001` (HTTPS).
All endpoints are versioned under **`/api/v1`**. All request/response bodies are
**JSON**, except image uploads which are **`multipart/form-data`**.

## Authentication & JWT storage

- Login returns a **JWT bearer token** in the JSON response body: `{ token, expiresAt, user }`.
  **No cookie is set.** The WebClient (Razor Pages) stores the token in the
  browser's **`localStorage`** and sends it on every protected request as an
  HTTP header:

  ```
  Authorization: Bearer <token>
  ```

- Logout is client-side only: the client clears the token from `localStorage`
  and redirects to the login page. There is no server logout endpoint.
- Token lifetime: 720 minutes (12h) by default (`Jwt:ExpiryMinutes`). After
  expiry, protected endpoints return `401`; the client should redirect to login.
- Endpoints marked **Auth: required** need the header. Missing/invalid token ->
  `401 Unauthorized`. Acting on a resource you do not own -> `403 Forbidden`.

## Common error shape

Every non-2xx response (except bare `401` from the auth middleware) returns:

```json
{ "message": "human-readable reason" }
```

## Image URLs

Product images and avatars are served as **static files by this API** from
`wwwroot/uploads`. Responses return **absolute, API-hosted URLs**, e.g.
`http://localhost:5000/uploads/ab12cd.jpg`. If an image fails to load, the client
should show a gray placeholder (the API does not guarantee a file still exists).

---

## Shared response objects

### UserDto
```json
{
  "id": 1,
  "username": "alice",
  "firstName": "Alice",
  "lastName": "Pratama",
  "gender": "Female",
  "phoneNumber": "081234567001",
  "address": "Jl. Melati No. 1, Jakarta",
  "birthDate": "1998-04-12T00:00:00",
  "avatarUrl": "http://localhost:5000/uploads/ab12.jpg",
  "lastLoginAt": "2026-12-13T08:00:00Z",
  "createdAt": "2026-11-01T03:00:00Z"
}
```
`avatarUrl` and `lastLoginAt` may be `null`.

### ProductDto
```json
{
  "id": 1,
  "sellerId": 1,
  "sellerName": "Alice Pratama",
  "sellerAvatarUrl": "http://localhost:5000/uploads/ab12.jpg",
  "sellerLastLoginAt": "2026-12-13T08:00:00Z",
  "name": "iPhone 13 128GB Bekas",
  "price": 6500000.00,
  "description": "Mulus 95% ...",
  "status": "active",
  "createdAt": "2026-12-10T10:00:00Z",
  "images": [
    { "id": 1, "url": "http://localhost:5000/uploads/seed-iphone-1.jpg", "sortOrder": 0 },
    { "id": 2, "url": "http://localhost:5000/uploads/seed-iphone-2.jpg", "sortOrder": 1 }
  ]
}
```
- `status` is always `"active"` or `"sold"`.
- `images` is **ordered by `sortOrder` ascending**; each item carries `id`, `url`, `sortOrder`.
- `sellerName`, `sellerAvatarUrl`, `sellerLastLoginAt` describe the seller (for the
  buyer detail page's seller-info card / "last active"). `sellerAvatarUrl` and
  `sellerLastLoginAt` may be `null`.

### CommentDto
```json
{
  "id": 1, "productId": 1, "userId": 2,
  "userName": "Budi Santoso",
  "userAvatarUrl": null,
  "body": "Masih ada barangnya gan?",
  "createdAt": "2026-12-11T08:15:00Z"
}
```

### NotificationDto
```json
{
  "id": 1,
  "senderUserId": 2,
  "senderName": "Budi Santoso",
  "productId": 1,
  "productName": "iPhone 13 128GB Bekas",
  "messagePreview": "Masih ada barangnya gan?",
  "createdAt": "2026-12-11T08:15:00Z",
  "isRead": false
}
```
`createdAt` is a **raw ISO-8601 timestamp**; the client formats relative time
("2 mins ago"). `productId`/`productName`/`messagePreview` may be `null`.

---

## AUTH

### POST `/api/v1/auth/register`
Auth: none. Body (JSON):
```json
{
  "username": "newuser",
  "password": "Secret123",
  "confirmPassword": "Secret123",
  "firstName": "New",
  "lastName": "User",
  "birthDate": "2000-05-20",
  "gender": "Male",
  "phoneNumber": "081200000000",
  "address": "Jl. Contoh No. 9"
}
```
Rules enforced server-side:
- `username`, `password`, `firstName`, `phoneNumber`, `birthDate` required.
- `password` must equal `confirmPassword` -> else `400 { "message": "Kata sandi tidak cocok" }`.
- `phoneNumber` digits only -> else `400`.
- **Birth-of-date validation**: future date -> `400 { "message": "Tanggal lahir tidak boleh di masa depan." }`;
  under 13 years old -> `400 { "message": "Usia minimal 13 tahun." }`.
- Duplicate username -> `409 { "message": "Username telah digunakan, silakan pilih yang lain" }`.

Responses:
- `201 Created`: `{ "message": "Registrasi berhasil!", "user": UserDto }`
- `400` validation; `409` duplicate username.

### POST `/api/v1/auth/login`
Auth: none. Body:
```json
{ "username": "alice", "password": "Password123" }
```
Responses:
- `200 OK`:
  ```json
  { "token": "<jwt>", "expiresAt": "2026-12-14T08:00:00Z", "user": UserDto }
  ```
- `401 { "message": "Username atau password salah" }` - unknown user or wrong password.
- `429 { "message": "Terlalu banyak percobaan, coba lagi nanti" }` - brute-force
  lockout: after **5 failed attempts** on one account, that account is locked for
  15 minutes; further attempts return `429` until the window passes.

---

## PRODUCTS

### GET `/api/v1/products?search=&page=`
Auth: optional. Marketplace listing.
- `search` (optional): matches product name or description (contains).
- `page` (optional, default 1): page size is fixed at **30** (max).
- Excludes `status = "sold"`. If the caller is authenticated, **their own**
  products are excluded (those belong in `mine`).

Response `200`:
```json
{
  "items": [ ProductDto, ... ],
  "page": 1, "pageSize": 30, "totalCount": 42, "totalPages": 2
}
```

### GET `/api/v1/products/mine`
Auth: required. The caller's own products, **including sold**. Response `200`:
`[ ProductDto, ... ]`.

### GET `/api/v1/products/{id}`
Auth: optional. Response `200`: `ProductDto`. `404` if not found.
(Used by both buyer and seller detail pages; the client hides the seller-info
card on the seller's own view.)

### POST `/api/v1/products`
Auth: required. **`multipart/form-data`**. Fields:
| field | type | notes |
|-------|------|-------|
| `name` | text | required |
| `price` | text (number) | required, `> 0`, pure number (no separators) |
| `description` | text | optional, max 2000 chars |
| `images` | file (repeated) | **1-10 files**, `.jpg/.jpeg/.png` only, <=5MB each |

Send `images` once per file (same field name repeated). Responses:
- `201 Created`: `ProductDto` (with `Location` header to the new product).
- `400` validation (missing name, price <= 0, 0 or >10 images, wrong type/size).

### PUT `/api/v1/products/{id}`
Auth: required, **owner only**. Updates text fields only. Body (JSON):
```json
{ "name": "New name", "price": 150000, "description": "max 2000 chars" }
```
Responses: `200 ProductDto`; `400` validation; `403` not owner; `404` not found.

### POST `/api/v1/products/{id}/images`
Auth: required, **owner only**. Adds **one** image (the "+ Add Photo" action).
`multipart/form-data`, single field `image` (file, `.jpg/.jpeg/.png`, <=5MB).
Rejects if the product already has 10 images.
Responses: `200 ProductDto` (updated image list); `400`; `403`; `404`.

### DELETE `/api/v1/products/{id}/images/{imageId}`
Auth: required, **owner only**. Deletes **one** image (the red-X per thumbnail).
Refuses to delete the last remaining image (`400`, product needs >= 1 image).
Responses: `200 ProductDto` (updated image list); `400`; `403`; `404`.

### DELETE `/api/v1/products/{id}`
Auth: required, **owner only**. Responses: `204 No Content`; `403`; `404`.

### POST `/api/v1/products/{id}/mark-sold`
Auth: required, **owner only**. Sets `status = "sold"`. The product then
disappears from the marketplace listing and shows a SOLD badge in "My Listings".
Responses: `200 ProductDto`; `403`; `404`.

---

## COMMENTS

### GET `/api/v1/products/{productId}/comments`
Auth: optional. Response `200`: `[ CommentDto, ... ]` ordered oldest-first.
`404` if the product does not exist.

### POST `/api/v1/products/{productId}/comments`
Auth: required. Body:
```json
{ "body": "comment text" }
```
Rules:
- Empty/whitespace -> `400 { "message": "Komentar tidak boleh kosong" }`.
- Over 500 chars -> `400`.
- On success, **a Notification row is created for the product's seller** (unless
  the commenter is the seller).

Responses: `201 Created`: `CommentDto`; `400`; `404` product not found.

---

## NOTIFICATIONS

### GET `/api/v1/notifications`
Auth: required. The current user's notifications, newest first. Response `200`:
`[ NotificationDto, ... ]`. `createdAt` is a **raw timestamp** - the client
formats relative time.

### POST `/api/v1/notifications/{id}/read`
Auth: required. Marks one of the caller's notifications as read.
Responses: `204 No Content`; `404` not found / not owned.

---

## PROFILE

### GET `/api/v1/profile`
Auth: required. Response `200`: `UserDto` of the current user.

### PUT `/api/v1/profile`
Auth: required. **`multipart/form-data`** (so an avatar can be uploaded in the
same request). Fields:
| field | type | notes |
|-------|------|-------|
| `firstName` | text | **required** |
| `lastName` | text | optional |
| `phoneNumber` | text | **required**, digits only |
| `address` | text | **required** |
| `gender` | text | optional |
| `avatar` | file | optional, **<=2MB**, `.jpg/.jpeg/.png` only |

The avatar field name is exactly **`avatar`**. Oversized or wrong-type avatar ->
`400`. Response `200`: updated `UserDto` (new `avatarUrl` if uploaded).

### PUT `/api/v1/profile/password`
Auth: required. Body (JSON) - **isolated from the profile form**:
```json
{ "currentPassword": "old", "newPassword": "new", "confirmPassword": "new" }
```
Rules:
- All three required -> else `400`.
- `currentPassword` must verify -> else `400 { "message": "Kata sandi saat ini salah." }`.
- `newPassword` must equal `confirmPassword` -> else `400 { "message": "Sandi baru tidak cocok" }`.

Responses: `204 No Content`; `400`.

---

## CORS

The API allows the WebClient origin(s) configured under `Cors:AllowedOrigins`
(defaults include `http://localhost:5173`, `https://localhost:7001`,
`http://localhost:5001`). Any header and method are allowed from those origins.

## Status code summary

| code | meaning |
|------|---------|
| 200 | success with body |
| 201 | created (register, product create, comment) |
| 204 | success, no body (delete, mark-read, change password) |
| 400 | validation error (`{ message }`) |
| 401 | not authenticated / bad login |
| 403 | authenticated but not the owner |
| 404 | resource not found |
| 409 | username already taken |
| 429 | brute-force lockout (5 fails/account) |

On upload the client should also handle transport-level `503/504` timeouts with
the message "Koneksi terputus saat mengunggah, silakan coba lagi".
