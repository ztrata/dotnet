using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ztrata.Data.Tests;

public class BelongsToTests
{
    [Fact]
    public void Attribute_Gives_The_Same_Tables_As_OnModelCreating()
    {
        using var attribute = new AttributeDb();
        using var configured = new ConfiguredDb();

        var script = attribute.Database.GenerateCreateScript();

        Assert.Contains("FOREIGN KEY (\"WriterId\") REFERENCES \"Writers\" (\"Id\") ON DELETE CASCADE", script);
        Assert.Contains("CREATE INDEX", script);
        Assert.Equal(configured.Database.GenerateCreateScript(), script);
    }

    [Fact]
    public void Nullable_Keys_Are_Optional()
    {
        using var db = new AttributeDb();

        Assert.True(GetKey<Article>(db, nameof(Article.WriterId)).IsRequired);
        Assert.False(GetKey<Article>(db, nameof(Article.EditorId)).IsRequired);
    }

    [Fact]
    public void Navigation_Properties_Use_The_Key_With_The_Attribute()
    {
        using var db = new NavigationDb();

        var key = Assert.Single(db.Model.FindEntityType(typeof(Chapter))!.GetForeignKeys());

        Assert.Equal(nameof(Chapter.WrittenIn), Assert.Single(key.Properties).Name);
        Assert.Equal(nameof(Book.Chapters), key.PrincipalToDependent!.Name);
        Assert.DoesNotContain(db.Model.FindEntityType(typeof(Chapter))!.GetProperties(), property => property.IsShadowProperty());
    }

    [Fact]
    public void OnModelCreating_Takes_Precedence()
    {
        using var db = new RestrictedDb();

        Assert.Equal(DeleteBehavior.Restrict, GetKey<Article>(db, nameof(Article.WriterId)).DeleteBehavior);
    }

    [Fact]
    public void Explains_When_The_Other_Model_Is_Missing()
    {
        using var db = new MissingDb();

        var exception = Assert.Throws<InvalidOperationException>(() => db.Model);
        Assert.Contains("'Article.EditorId' belongs to", exception.Message);
        Assert.Contains("DbSet<Writer>", exception.Message);
    }

    [Fact]
    public void Explains_When_The_Key_Has_Another_Type()
    {
        using var db = new MismatchedDb();

        var exception = Assert.Throws<InvalidOperationException>(() => db.Model);
        Assert.Contains("'Mismatched' to 'Writer'", exception.Message);
        Assert.Contains("WriterId", exception.Message);
    }

    private static IForeignKey GetKey<T>(DbContext db, string property) =>
        Assert.Single(db.Model.FindEntityType(typeof(T))!.GetForeignKeys(), key => key.Properties.Single().Name == property);

    public class Writer : Model<Writer>;

    public class Article : Model<Article>
    {
        [BelongsTo<Writer>]
        public int WriterId { get; set; }

        [BelongsTo<Writer>]
        public int? EditorId { get; set; }
    }

    public class PlainArticle : Model<PlainArticle>
    {
        public int WriterId { get; set; }

        public int? EditorId { get; set; }
    }

    public class Book : Model<Book>
    {
        public List<Chapter> Chapters { get; } = [];
    }

    public class Chapter : Model<Chapter>
    {
        [BelongsTo<Book>]
        public int WrittenIn { get; set; }
    }

    public class Mismatched : Model<Mismatched>
    {
        [BelongsTo<Writer>]
        public Guid WriterId { get; set; }
    }

    public abstract class TestContextBase : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite("Data Source=:memory:").UseZtrata();
    }

    public class AttributeDb : TestContextBase
    {
        public DbSet<Writer> Writers => Set<Writer>();

        public DbSet<Article> Articles => Set<Article>();
    }

    public class ConfiguredDb : TestContextBase
    {
        public DbSet<Writer> Writers => Set<Writer>();

        public DbSet<PlainArticle> Articles => Set<PlainArticle>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Writer>().HasMany<PlainArticle>().WithOne().HasForeignKey(article => article.WriterId);
            modelBuilder.Entity<Writer>().HasMany<PlainArticle>().WithOne().HasForeignKey(article => article.EditorId);
        }
    }

    public class NavigationDb : TestContextBase
    {
        public DbSet<Book> Books => Set<Book>();
    }

    public class RestrictedDb : AttributeDb
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Writer>()
            .HasMany<Article>().WithOne().HasForeignKey(article => article.WriterId).OnDelete(DeleteBehavior.Restrict);
    }

    public class MissingDb : TestContextBase
    {
        public DbSet<Article> Articles => Set<Article>();
    }

    public class MismatchedDb : TestContextBase
    {
        public DbSet<Writer> Writers => Set<Writer>();

        public DbSet<Mismatched> Items => Set<Mismatched>();
    }
}
