using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Binsera.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaahLeadHistoryAndLeadTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DismissedOnUtc",
                schema: "dbo",
                table: "raah_Lead",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ViewedOnUtc",
                schema: "dbo",
                table: "raah_Lead",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "raah_LeadHistory",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadId = table.Column<long>(type: "bigint", nullable: false),
                    EventType = table.Column<byte>(type: "tinyint", nullable: false),
                    ActorType = table.Column<byte>(type: "tinyint", nullable: false),
                    ActorMemberId = table.Column<long>(type: "bigint", nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OccurredOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_LeadHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_LeadHistory_raah_Lead_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "raah_Lead",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_raah_LeadHistory_LeadId_OccurredOnUtc",
                schema: "dbo",
                table: "raah_LeadHistory",
                columns: new[] { "LeadId", "OccurredOnUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "raah_LeadHistory",
                schema: "dbo");

            migrationBuilder.DropColumn(
                name: "DismissedOnUtc",
                schema: "dbo",
                table: "raah_Lead");

            migrationBuilder.DropColumn(
                name: "ViewedOnUtc",
                schema: "dbo",
                table: "raah_Lead");
        }
    }
}
