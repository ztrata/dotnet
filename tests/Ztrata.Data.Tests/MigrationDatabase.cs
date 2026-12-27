using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ztrata.Data.Tests;

public class Product
{
    public int Id { get; set; }

    public required string Name { get; set; }
}

/// <summary>Its migrations match its models.</summary>
public class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}

/// <summary>Its last migration has a mistake.</summary>
public class BrokenDb(DbContextOptions<BrokenDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}

/// <summary>Its models have a column that its migration doesn't.</summary>
public class ChangedDb(DbContextOptions<ChangedDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Product>().Property<int>("Stock");
}

/// <summary>Stands for a context that needs something this app doesn't have.</summary>
public class UncreatableDb : DbContext
{
    public UncreatableDb(DbContextOptions<UncreatableDb> options) : base(options) =>
        throw new InvalidOperationException("Not configured");
}

public abstract class CreateProducts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.CreateTable(
        "Products",
        table => new
        {
            Id = table.Column<int>("INTEGER").Annotation("Sqlite:Autoincrement", true),
            Name = table.Column<string>("TEXT"),
        },
        constraints: table => table.PrimaryKey("PK_Products", product => product.Id));
}

[DbContext(typeof(ShopDb)), Migration("20260101000000_Initial")]
public class ShopInitial : CreateProducts;

[DbContext(typeof(ShopDb)), Migration("20260102000000_AddProduct")]
public class ShopAddProduct : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("INSERT INTO Products (Name) VALUES ('First')");
}

[DbContext(typeof(ShopDb)), Migration("20260103000000_AddAnother")]
public class ShopAddAnother : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("INSERT INTO Products (Name) VALUES ('Second')");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new InvalidOperationException("Migrating should never undo anything.");
}

[DbContext(typeof(BrokenDb)), Migration("20260101000000_Initial")]
public class BrokenInitial : CreateProducts;

[DbContext(typeof(BrokenDb)), Migration("20260102000000_Mistake")]
public class BrokenMistake : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("INSERT INTO Missing VALUES (1)");
}

[DbContext(typeof(BrokenDb)), Migration("20260103000000_Never")]
public class BrokenNever : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
    }
}

[DbContext(typeof(ChangedDb)), Migration("20260101000000_Initial")]
public class ChangedInitial : CreateProducts;

public abstract class ProductSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => modelBuilder
        // EF Core only warns about changed models if an older version wrote the snapshot.
        .HasAnnotation("ProductVersion", ProductInfo.GetVersion())
        .Entity("Ztrata.Data.Tests.Product", product =>
        {
            product.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            product.Property<string>("Name").IsRequired().HasColumnType("TEXT");
            product.HasKey("Id");
            product.ToTable("Products");
        });
}

[DbContext(typeof(ShopDb))]
public class ShopSnapshot : ProductSnapshot;

[DbContext(typeof(BrokenDb))]
public class BrokenSnapshot : ProductSnapshot;

[DbContext(typeof(ChangedDb))]
public class ChangedSnapshot : ProductSnapshot;
