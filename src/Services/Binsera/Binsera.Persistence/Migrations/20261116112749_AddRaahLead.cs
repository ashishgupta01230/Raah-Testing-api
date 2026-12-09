using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Binsera.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaahLead : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "raah_Lead",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    MatchGroupId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ForMemberId = table.Column<long>(type: "bigint", nullable: false),
                    MatchedMemberId = table.Column<long>(type: "bigint", nullable: false),
                    ForRouteId = table.Column<long>(type: "bigint", nullable: false),
                    MatchedRouteId = table.Column<long>(type: "bigint", nullable: false),
                    ForRouteVersionId = table.Column<long>(type: "bigint", nullable: false),
                    MatchedRouteVersionId = table.Column<long>(type: "bigint", nullable: false),
                    ForStartCity = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    ForEndCity = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    MatchedStartCity = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    MatchedEndCity = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    LegsMatched = table.Column<int>(type: "int", nullable: false),
                    FullRouteLegs = table.Column<int>(type: "int", nullable: false),
                    TotalSharedPoints = table.Column<int>(type: "int", nullable: false),
                    AvgTimeGapMinutes = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    CommonDaysTotal = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    InputsHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ConfigFingerprint = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CalculatedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_Lead", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_Lead_member_Master_ForMemberId",
                        column: x => x.ForMemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_raah_Lead_member_Master_MatchedMemberId",
                        column: x => x.MatchedMemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_MatchingJob",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Trigger = table.Column<byte>(type: "tinyint", nullable: false),
                    RouteId = table.Column<long>(type: "bigint", nullable: true),
                    MemberAId = table.Column<long>(type: "bigint", nullable: true),
                    MemberBId = table.Column<long>(type: "bigint", nullable: true),
                    RunId = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    EnqueuedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DedupeKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_MatchingJob", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "raah_MatchingRun",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Trigger = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    RoutesEvaluated = table.Column<int>(type: "int", nullable: false),
                    LeadsCreated = table.Column<int>(type: "int", nullable: false),
                    LeadsUpdated = table.Column<int>(type: "int", nullable: false),
                    LeadsWithdrawn = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RequestedBy = table.Column<long>(type: "bigint", nullable: false),
                    ErrorSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_MatchingRun", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "raah_LeadLegResult",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadId = table.Column<long>(type: "bigint", nullable: false),
                    LegType = table.Column<byte>(type: "tinyint", nullable: false),
                    Matched = table.Column<bool>(type: "bit", nullable: false),
                    MatchType = table.Column<byte>(type: "tinyint", nullable: false),
                    SharedPointCount = table.Column<int>(type: "int", nullable: false),
                    TimeDifferenceMinutes = table.Column<int>(type: "int", nullable: false),
                    CommonDaysCount = table.Column<int>(type: "int", nullable: false),
                    ForDepartureMinutes = table.Column<int>(type: "int", nullable: false),
                    MatchedDepartureMinutes = table.Column<int>(type: "int", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_LeadLegResult", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_LeadLegResult_raah_Lead_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "raah_Lead",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_LeadCommonDay",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadLegResultId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_LeadCommonDay", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_LeadCommonDay_raah_LeadLegResult_LeadLegResultId",
                        column: x => x.LeadLegResultId,
                        principalSchema: "dbo",
                        principalTable: "raah_LeadLegResult",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_LeadPointPair",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeadLegResultId = table.Column<long>(type: "bigint", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ForPointOrder = table.Column<int>(type: "int", nullable: false),
                    ForPointName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MatchedPointOrder = table.Column<int>(type: "int", nullable: false),
                    MatchedPointName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Similarity = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_LeadPointPair", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_LeadPointPair_raah_LeadLegResult_LeadLegResultId",
                        column: x => x.LeadLegResultId,
                        principalSchema: "dbo",
                        principalTable: "raah_LeadLegResult",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_ForMemberId_MatchedMemberId",
                schema: "dbo",
                table: "raah_Lead",
                columns: new[] { "ForMemberId", "MatchedMemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_ForMemberId_Status_LegsMatched_FullRouteLegs_TotalSharedPoints_AvgTimeGapMinutes_CommonDaysTotal_CreatedDate",
                schema: "dbo",
                table: "raah_Lead",
                columns: new[] { "ForMemberId", "Status", "LegsMatched", "FullRouteLegs", "TotalSharedPoints", "AvgTimeGapMinutes", "CommonDaysTotal", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_ForRouteId",
                schema: "dbo",
                table: "raah_Lead",
                column: "ForRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_LeadNumber",
                schema: "dbo",
                table: "raah_Lead",
                column: "LeadNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_MatchedMemberId",
                schema: "dbo",
                table: "raah_Lead",
                column: "MatchedMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_MatchedRouteId",
                schema: "dbo",
                table: "raah_Lead",
                column: "MatchedRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_raah_Lead_MatchGroupId_ForMemberId",
                schema: "dbo",
                table: "raah_Lead",
                columns: new[] { "MatchGroupId", "ForMemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_LeadCommonDay_LeadLegResultId_DayOfWeek",
                schema: "dbo",
                table: "raah_LeadCommonDay",
                columns: new[] { "LeadLegResultId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_LeadLegResult_LeadId_LegType",
                schema: "dbo",
                table: "raah_LeadLegResult",
                columns: new[] { "LeadId", "LegType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_LeadPointPair_LeadLegResultId_Sequence",
                schema: "dbo",
                table: "raah_LeadPointPair",
                columns: new[] { "LeadLegResultId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_MatchingJob_Status_EnqueuedAt",
                schema: "dbo",
                table: "raah_MatchingJob",
                columns: new[] { "Status", "EnqueuedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_RaahMatchingJob_PendingDedupe",
                schema: "dbo",
                table: "raah_MatchingJob",
                column: "DedupeKey",
                unique: true,
                filter: "[Status] = 1 AND [IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_raah_MatchingRun_Status_StartedAt",
                schema: "dbo",
                table: "raah_MatchingRun",
                columns: new[] { "Status", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "raah_LeadCommonDay",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_LeadPointPair",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_MatchingJob",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_MatchingRun",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_LeadLegResult",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_Lead",
                schema: "dbo");
        }
    }
}
