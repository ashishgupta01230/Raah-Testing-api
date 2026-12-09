using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Binsera.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaahMemberProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "raah_MemberEmailChange",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<long>(type: "bigint", nullable: false),
                    NewEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConsumedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_MemberEmailChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_MemberEmailChange_member_Master_MemberId",
                        column: x => x.MemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_MemberProfile",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MemberId = table.Column<long>(type: "bigint", nullable: false),
                    JourneyRole = table.Column<byte>(type: "tinyint", nullable: false),
                    VehicleType = table.Column<byte>(type: "tinyint", nullable: true),
                    PhotoMediaId = table.Column<long>(type: "bigint", nullable: true),
                    RatingAverage = table.Column<decimal>(type: "decimal(2,1)", precision: 2, scale: 1, nullable: true),
                    RatingCount = table.Column<int>(type: "int", nullable: false),
                    ProfileCompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_MemberProfile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_MemberProfile_member_Master_MemberId",
                        column: x => x.MemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_raah_MemberEmailChange_MemberId_Status",
                schema: "dbo",
                table: "raah_MemberEmailChange",
                columns: new[] { "MemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_MemberEmailChange_NormalizedEmail",
                schema: "dbo",
                table: "raah_MemberEmailChange",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_raah_MemberEmailChange_TokenHash",
                schema: "dbo",
                table: "raah_MemberEmailChange",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_MemberProfile_JourneyRole",
                schema: "dbo",
                table: "raah_MemberProfile",
                column: "JourneyRole");

            migrationBuilder.CreateIndex(
                name: "IX_raah_MemberProfile_MemberId",
                schema: "dbo",
                table: "raah_MemberProfile",
                column: "MemberId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "raah_MemberEmailChange",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_MemberProfile",
                schema: "dbo");
        }
    }
}
