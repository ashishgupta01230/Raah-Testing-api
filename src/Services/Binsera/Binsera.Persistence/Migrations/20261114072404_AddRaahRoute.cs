using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Binsera.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaahRoute : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "raah_Route",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    MemberId = table.Column<long>(type: "bigint", nullable: false),
                    RouteType = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    CurrentVersionNo = table.Column<int>(type: "int", nullable: false),
                    ActiveSinceUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivationReasonCode = table.Column<byte>(type: "tinyint", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_Route", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_Route_member_Master_MemberId",
                        column: x => x.MemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_RouteVersion",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteId = table.Column<long>(type: "bigint", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    StartCityId = table.Column<int>(type: "int", nullable: true),
                    EndCityId = table.Column<int>(type: "int", nullable: true),
                    StartCityName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    EndCityName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    HasReturnLeg = table.Column<bool>(type: "bit", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    ActivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeactivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ChangeReason = table.Column<byte>(type: "tinyint", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_RouteVersion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_RouteVersion_raah_Route_RouteId",
                        column: x => x.RouteId,
                        principalSchema: "dbo",
                        principalTable: "raah_Route",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_RouteLeg",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteVersionId = table.Column<long>(type: "bigint", nullable: false),
                    LegType = table.Column<byte>(type: "tinyint", nullable: false),
                    DepartureTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_RouteLeg", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_RouteLeg_raah_RouteVersion_RouteVersionId",
                        column: x => x.RouteVersionId,
                        principalSchema: "dbo",
                        principalTable: "raah_RouteVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_RouteLegDay",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteLegId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_RouteLegDay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_RouteLegDay_raah_RouteLeg_RouteLegId",
                        column: x => x.RouteLegId,
                        principalSchema: "dbo",
                        principalTable: "raah_RouteLeg",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_RoutePoint",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RouteLegId = table.Column<long>(type: "bigint", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_RoutePoint", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_RoutePoint_raah_RouteLeg_RouteLegId",
                        column: x => x.RouteLegId,
                        principalSchema: "dbo",
                        principalTable: "raah_RouteLeg",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Route_MemberId_Status",
                schema: "dbo",
                table: "raah_Route",
                columns: new[] { "MemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Route_RouteNumber",
                schema: "dbo",
                table: "raah_Route",
                column: "RouteNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RaahRoute_Member_Active",
                schema: "dbo",
                table: "raah_Route",
                column: "MemberId",
                unique: true,
                filter: "[Status] = 2 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "UX_RaahRoute_Member_Draft",
                schema: "dbo",
                table: "raah_Route",
                column: "MemberId",
                unique: true,
                filter: "[Status] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_raah_RouteLeg_RouteVersionId_LegType",
                schema: "dbo",
                table: "raah_RouteLeg",
                columns: new[] { "RouteVersionId", "LegType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_RouteLegDay_RouteLegId_DayOfWeek",
                schema: "dbo",
                table: "raah_RouteLegDay",
                columns: new[] { "RouteLegId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_RoutePoint_RouteLegId_Order",
                schema: "dbo",
                table: "raah_RoutePoint",
                columns: new[] { "RouteLegId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_RouteVersion_RouteId_VersionNo",
                schema: "dbo",
                table: "raah_RouteVersion",
                columns: new[] { "RouteId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RaahRouteVersion_Current",
                schema: "dbo",
                table: "raah_RouteVersion",
                column: "RouteId",
                unique: true,
                filter: "[IsCurrent] = 1 AND [IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "raah_RouteLegDay",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_RoutePoint",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_RouteLeg",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_RouteVersion",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_Route",
                schema: "dbo");
        }
    }
}
