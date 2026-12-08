using Microsoft.EntityFrameworkCore;

namespace Znanie.Data;

/// <summary>
/// Догоняет схему уже существующей базы: EnsureCreated() не добавляет новые таблицы
/// и столбцы в готовый файл. Когда перейдём на миграции EF Core, класс можно удалить.
/// </summary>
public static class SchemaUpgrader
{
    public static async Task EnsureSchemaAsync(StoreDbContext db)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS "BookCoverFiles" (
                "BookId" TEXT NOT NULL CONSTRAINT "PK_BookCoverFiles" PRIMARY KEY,
                "MediaType" TEXT NOT NULL, "Data" BLOB NOT NULL,
                CONSTRAINT "FK_BookCoverFiles_Books_BookId"
                    FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS "Orders" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY AUTOINCREMENT,
                "RequestId" TEXT NOT NULL, "Name" TEXT NOT NULL, "Phone" TEXT NOT NULL, "Email" TEXT NOT NULL,
                "Address" TEXT NOT NULL, "Comment" TEXT NULL, "CreatedAt" TEXT NOT NULL, "Status" INTEGER NOT NULL,
                "Subtotal" TEXT NOT NULL, "DeliveryCost" TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Orders_RequestId" ON "Orders" ("RequestId");

            CREATE TABLE IF NOT EXISTS "OrderItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_OrderItems" PRIMARY KEY AUTOINCREMENT,
                "OrderId" INTEGER NOT NULL, "BookId" TEXT NOT NULL, "Title" TEXT NOT NULL,
                "UnitPrice" TEXT NOT NULL, "Quantity" INTEGER NOT NULL,
                CONSTRAINT "FK_OrderItems_Orders_OrderId"
                    FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_OrderItems_OrderId" ON "OrderItems" ("OrderId");

            CREATE TABLE IF NOT EXISTS "FeedbackEntries" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_FeedbackEntries" PRIMARY KEY AUTOINCREMENT,
                "Name" TEXT NOT NULL, "Email" TEXT NOT NULL, "Phone" TEXT NULL,
                "Message" TEXT NOT NULL, "SubmittedAt" TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS "StaffUsers" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_StaffUsers" PRIMARY KEY AUTOINCREMENT,
                "UserName" TEXT NOT NULL, "DisplayName" TEXT NOT NULL, "PasswordHash" TEXT NOT NULL,
                "IsActive" INTEGER NOT NULL, "CreatedAt" TEXT NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_StaffUsers_UserName" ON "StaffUsers" ("UserName");

            CREATE TABLE IF NOT EXISTS "SiteSettings" (
                "Key" TEXT NOT NULL CONSTRAINT "PK_SiteSettings" PRIMARY KEY, "Value" TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS "MenuItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_MenuItems" PRIMARY KEY AUTOINCREMENT,
                "MenuType" TEXT NOT NULL, "Title" TEXT NOT NULL, "Url" TEXT NOT NULL,
                "SortOrder" INTEGER NOT NULL, "IsActive" INTEGER NOT NULL, "CssClass" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_MenuItems_MenuType_SortOrder" ON "MenuItems" ("MenuType", "SortOrder");

            CREATE TABLE IF NOT EXISTS "ContentBlocks" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContentBlocks" PRIMARY KEY AUTOINCREMENT,
                "Type" TEXT NOT NULL,
                "Code" TEXT NOT NULL,
                "Name" TEXT NOT NULL,
                "Description" TEXT NULL,
                "SortOrder" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContentBlocks_Type_Code" ON "ContentBlocks" ("Type", "Code");

            CREATE TABLE IF NOT EXISTS "ContentItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContentItems" PRIMARY KEY AUTOINCREMENT,
                "ContentBlockId" INTEGER NOT NULL,
                "Title" TEXT NOT NULL,
                "PreviewText" TEXT NULL,
                "ImagePath" TEXT NULL,
                "SortOrder" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL,
                "CreatedAt" TEXT NOT NULL,
                CONSTRAINT "FK_ContentItems_ContentBlocks_ContentBlockId"
                    FOREIGN KEY ("ContentBlockId") REFERENCES "ContentBlocks" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_ContentItems_ContentBlockId_SortOrder"
                ON "ContentItems" ("ContentBlockId", "SortOrder");

            CREATE TABLE IF NOT EXISTS "ContentItemProperties" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_ContentItemProperties" PRIMARY KEY AUTOINCREMENT,
                "ContentItemId" INTEGER NOT NULL,
                "Code" TEXT NOT NULL,
                "Value" TEXT NOT NULL,
                CONSTRAINT "FK_ContentItemProperties_ContentItems_ContentItemId"
                    FOREIGN KEY ("ContentItemId") REFERENCES "ContentItems" ("Id") ON DELETE CASCADE
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_ContentItemProperties_ContentItemId_Code"
                ON "ContentItemProperties" ("ContentItemId", "Code");

            CREATE TABLE IF NOT EXISTS "Collections" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Collections" PRIMARY KEY AUTOINCREMENT,
                "Slug" TEXT NOT NULL,
                "Title" TEXT NOT NULL,
                "Description" TEXT NULL,
                "SortOrder" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_Collections_Slug" ON "Collections" ("Slug");

            CREATE TABLE IF NOT EXISTS "CollectionBooks" (
                "CollectionId" INTEGER NOT NULL,
                "BookId" TEXT NOT NULL,
                "SortOrder" INTEGER NOT NULL,
                CONSTRAINT "PK_CollectionBooks" PRIMARY KEY ("CollectionId", "BookId"),
                CONSTRAINT "FK_CollectionBooks_Collections_CollectionId"
                    FOREIGN KEY ("CollectionId") REFERENCES "Collections" ("Id") ON DELETE CASCADE,
                CONSTRAINT "FK_CollectionBooks_Books_BookId"
                    FOREIGN KEY ("BookId") REFERENCES "Books" ("Id") ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS "IX_CollectionBooks_BookId" ON "CollectionBooks" ("BookId");
            """;

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync(sql);

        var bookColumns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS \"Value\" FROM pragma_table_info('Books')")
            .ToListAsync();

        if (!bookColumns.Contains("UpdatedAt", StringComparer.OrdinalIgnoreCase))
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"Books\" ADD COLUMN \"UpdatedAt\" TEXT NULL;");
        }

        // Разовое дополнение: у старых баннеров ссылка уже вела на товар,
        // поэтому проставляем BOOK_ID, чтобы картинка и ссылка брались из каталога.
        const string linkBannersToBooks = """
            INSERT INTO "ContentItemProperties" ("ContentItemId", "Code", "Value")
            SELECT item."Id", 'BOOK_ID', substr(link."Value", instr(link."Value", 'id=') + 3)
            FROM "ContentItems" item
            JOIN "ContentBlocks" block ON block."Id" = item."ContentBlockId"
            JOIN "ContentItemProperties" link
                ON link."ContentItemId" = item."Id" AND link."Code" = 'LINK'
            WHERE block."Code" = 'home_banners'
              AND link."Value" LIKE '/site/product.html?id=%'
              AND NOT EXISTS (
                  SELECT 1 FROM "ContentItemProperties" existing
                  WHERE existing."ContentItemId" = item."Id" AND existing."Code" = 'BOOK_ID'
              );
            """;

        await db.Database.ExecuteSqlRawAsync(linkBannersToBooks);
        await transaction.CommitAsync();
    }
}
