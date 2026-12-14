using Microsoft.EntityFrameworkCore;

namespace Znanie.Data;

public class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<FeedbackEntry> FeedbackEntries => Set<FeedbackEntry>();
    public DbSet<BookCoverFile> BookCoverFiles => Set<BookCoverFile>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();

    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();

    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();

    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<ContentImage> ContentImages => Set<ContentImage>();

    public DbSet<ContentItemProperty> ContentItemProperties => Set<ContentItemProperty>();

    public DbSet<Collection> Collections => Set<Collection>();

    public DbSet<CollectionBook> CollectionBooks => Set<CollectionBook>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>().Property(book => book.UpdatedAt).IsConcurrencyToken();
        modelBuilder.Entity<ContentImage>().HasKey(image => image.ContentItemId);
        modelBuilder.Entity<ContentImage>().HasOne<ContentItem>().WithOne()
            .HasForeignKey<ContentImage>(image => image.ContentItemId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BookCoverFile>().HasKey(cover => cover.BookId);
        modelBuilder.Entity<BookCoverFile>().HasOne<Book>().WithOne()
            .HasForeignKey<BookCoverFile>(cover => cover.BookId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Order>().HasIndex(order => order.RequestId).IsUnique();
        modelBuilder.Entity<Order>().HasMany(order => order.Items).WithOne()
            .HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<SiteSetting>().HasKey(setting => setting.Key);

        modelBuilder.Entity<StaffUser>()
            .HasIndex(user => user.UserName)
            .IsUnique();

        modelBuilder.Entity<MenuItem>()
            .HasIndex(item => new { item.MenuType, item.SortOrder });

        modelBuilder.Entity<ContentBlock>()
            .HasIndex(block => new { block.Type, block.Code })
            .IsUnique();

        modelBuilder.Entity<ContentBlock>()
            .HasMany(block => block.Items)
            .WithOne(item => item.Block)
            .HasForeignKey(item => item.ContentBlockId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ContentItem>()
            .HasIndex(item => new { item.ContentBlockId, item.SortOrder });

        modelBuilder.Entity<ContentItemProperty>()
            .HasIndex(property => new { property.ContentItemId, property.Code })
            .IsUnique();

        modelBuilder.Entity<ContentItemProperty>()
            .HasOne(property => property.Item)
            .WithMany(item => item.Properties)
            .HasForeignKey(property => property.ContentItemId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Collection>()
            .HasIndex(collection => collection.Slug)
            .IsUnique();

        modelBuilder.Entity<CollectionBook>()
            .HasKey(link => new { link.CollectionId, link.BookId });

        modelBuilder.Entity<CollectionBook>()
            .HasOne(link => link.Collection)
            .WithMany(collection => collection.Books)
            .HasForeignKey(link => link.CollectionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CollectionBook>()
            .HasOne(link => link.Book)
            .WithMany()
            .HasForeignKey(link => link.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        base.OnModelCreating(modelBuilder);
    }
}
