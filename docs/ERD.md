# Binus Marketplace - Entity Relationship Diagram

The backend uses five tables. `Users` own `Products`; each product has many
`ProductImages` and many `Comments`; posting a comment on another user's product
creates a `Notification` row addressed to that product's seller.

```mermaid
erDiagram
    USERS ||--o{ PRODUCTS       : "sells"
    USERS ||--o{ COMMENTS       : "writes"
    USERS ||--o{ NOTIFICATIONS  : "receives (RecipientUserId)"
    USERS ||--o{ NOTIFICATIONS  : "sends (SenderUserId)"
    PRODUCTS ||--o{ PRODUCTIMAGES : "has"
    PRODUCTS ||--o{ COMMENTS      : "has"
    PRODUCTS ||--o{ NOTIFICATIONS : "references"

    USERS {
        int      Id PK
        nvarchar Username "UNIQUE"
        nvarchar PasswordHash "BCrypt"
        nvarchar FirstName
        nvarchar LastName "nullable"
        datetime BirthDate
        nvarchar Gender "nullable"
        nvarchar PhoneNumber "nullable"
        nvarchar Address "nullable"
        nvarchar AvatarPath "nullable, relative path"
        datetime LastLoginAt "nullable"
        datetime CreatedAt
        int      FailedLoginCount "brute-force counter"
        datetime LockoutEndAt "nullable, lockout until"
    }

    PRODUCTS {
        int      Id PK
        int      SellerId FK "-> Users.Id"
        nvarchar Name
        decimal  Price "DECIMAL(18,2)"
        nvarchar Description "nullable, max 2000"
        nvarchar Status "'active' | 'sold'"
        datetime CreatedAt
    }

    PRODUCTIMAGES {
        int      Id PK
        int      ProductId FK "-> Products.Id, cascade delete"
        nvarchar ImagePath "relative path e.g. uploads/x.jpg"
        int      SortOrder "gallery order"
    }

    COMMENTS {
        int      Id PK
        int      ProductId FK "-> Products.Id, cascade delete"
        int      UserId FK "-> Users.Id"
        nvarchar Body "max 500"
        datetime CreatedAt
    }

    NOTIFICATIONS {
        int      Id PK
        int      RecipientUserId FK "-> Users.Id (seller)"
        int      SenderUserId FK "-> Users.Id (commenter)"
        int      ProductId FK "-> Products.Id, nullable"
        nvarchar MessagePreview "nullable, comment preview"
        datetime CreatedAt
        bit      IsRead
    }
```

## Relationships and delete behavior

- **Users -> Products** (one-to-many via `SellerId`). Restrict delete: a user with
  products cannot be removed without first removing the products.
- **Products -> ProductImages** (one-to-many). **Cascade delete**: deleting a
  product deletes its images.
- **Products -> Comments** (one-to-many). **Cascade delete**.
- **Users -> Comments** (one-to-many via `UserId`). Restrict delete.
- **Notifications** reference a recipient user, a sender user, and (optionally) a
  product. User links restrict delete; the product link is nullable so a product
  can be removed while its notification history survives (set null).

## Notes

- `Status` is constrained to `'active'` or `'sold'` (CHECK constraint in
  `schema.sql`). The marketplace listing excludes `'sold'`; the seller's own
  "My Listings" view includes them.
- Passwords are stored only as BCrypt hashes (`PasswordHash`); plaintext is never
  persisted.
- Timestamps are stored in UTC (`SYSUTCDATETIME()` / `DateTime.UtcNow`). The API
  returns raw ISO-8601 timestamps and the client formats relative time.
