using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZtrataApp.Data.Migrations
{
  /// <inheritdoc />
  public partial class AddTwoFactor : Migration
  {
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.CreateTable(
        name: "TwoFactors",
        columns: table => new
        {
          UserId = table.Column<int>(type: "INTEGER", nullable: false),
          Enabled = table.Column<bool>(type: "INTEGER", nullable: false),
          ProtectedKey = table.Column<string>(type: "TEXT", nullable: false),
          ProtectedRecoveryCodes = table.Column<string>(type: "TEXT", nullable: true),
          Version = table.Column<Guid>(type: "TEXT", nullable: false)
        },
        constraints: table =>
        {
          table.PrimaryKey("PK_TwoFactors", x => x.UserId);
          table.ForeignKey(
            name: "FK_TwoFactors_Users_UserId",
            column: x => x.UserId,
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
        });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
      migrationBuilder.DropTable(
        name: "TwoFactors");
    }
  }
}
