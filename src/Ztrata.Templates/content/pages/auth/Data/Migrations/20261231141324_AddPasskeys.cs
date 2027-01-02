using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZtrataApp.Data.Migrations
{
  /// <inheritdoc />
  public partial class AddPasskeys : Migration
  {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.CreateTable(
        name: "Passkeys",
        columns: table => new
        {
          Id = table.Column<int>(type: "INTEGER", nullable: false)
            .Annotation("Sqlite:Autoincrement", true),
          UserId = table.Column<int>(type: "INTEGER", nullable: false),
          Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
          LastUsedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
          CredentialId = table.Column<byte[]>(type: "BLOB", maxLength: 1023, nullable: false),
          PublicKey = table.Column<byte[]>(type: "BLOB", nullable: false),
          SignCount = table.Column<long>(type: "INTEGER", nullable: false),
          Transports = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
          IsUserVerified = table.Column<bool>(type: "INTEGER", nullable: false),
          IsBackupEligible = table.Column<bool>(type: "INTEGER", nullable: false),
          IsBackedUp = table.Column<bool>(type: "INTEGER", nullable: false),
          CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
          UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
        },
        constraints: table =>
        {
          table.PrimaryKey("PK_Passkeys", x => x.Id);
          table.ForeignKey(
            name: "FK_Passkeys_Users_UserId",
            column: x => x.UserId,
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
        });

      migrationBuilder.CreateIndex(
        name: "IX_Passkeys_CredentialId",
        table: "Passkeys",
        column: "CredentialId",
        unique: true);

      migrationBuilder.CreateIndex(
        name: "IX_Passkeys_UserId",
        table: "Passkeys",
        column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.DropTable(
        name: "Passkeys");
    }
  }
}
