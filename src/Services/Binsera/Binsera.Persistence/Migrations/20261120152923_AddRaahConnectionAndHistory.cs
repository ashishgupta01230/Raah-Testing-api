using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Binsera.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRaahConnectionAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "raah_Connection",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConnectionNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SenderMemberId = table.Column<long>(type: "bigint", nullable: false),
                    ReceiverMemberId = table.Column<long>(type: "bigint", nullable: false),
                    LowerMemberId = table.Column<long>(type: "bigint", nullable: false),
                    HigherMemberId = table.Column<long>(type: "bigint", nullable: false),
                    LeadId = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    RequestMessage = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SentOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RespondedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedByMemberId = table.Column<long>(type: "bigint", nullable: true),
                    EndReason = table.Column<byte>(type: "tinyint", nullable: true),
                    SenderRouteNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ReceiverRouteNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    SenderRouteVersion = table.Column<long>(type: "bigint", nullable: true),
                    ReceiverRouteVersion = table.Column<long>(type: "bigint", nullable: true),
                    SenderRouteSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReceiverRouteSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MatchSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<long>(type: "bigint", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_raah_Connection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_Connection_member_Master_ReceiverMemberId",
                        column: x => x.ReceiverMemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_raah_Connection_member_Master_SenderMemberId",
                        column: x => x.SenderMemberId,
                        principalSchema: "dbo",
                        principalTable: "member_Master",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_raah_Connection_raah_Lead_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "raah_Lead",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "raah_ConnectionHistory",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConnectionId = table.Column<long>(type: "bigint", nullable: false),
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
                    table.PrimaryKey("PK_raah_ConnectionHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_raah_ConnectionHistory_raah_Connection_ConnectionId",
                        column: x => x.ConnectionId,
                        principalSchema: "dbo",
                        principalTable: "raah_Connection",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_ConnectionNumber",
                schema: "dbo",
                table: "raah_Connection",
                column: "ConnectionNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_ExpiresOnUtc",
                schema: "dbo",
                table: "raah_Connection",
                column: "ExpiresOnUtc",
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_LeadId",
                schema: "dbo",
                table: "raah_Connection",
                column: "LeadId");

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_LowerMemberId_HigherMemberId_Status",
                schema: "dbo",
                table: "raah_Connection",
                columns: new[] { "LowerMemberId", "HigherMemberId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_ReceiverMemberId_Status_SentOnUtc",
                schema: "dbo",
                table: "raah_Connection",
                columns: new[] { "ReceiverMemberId", "Status", "SentOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_Connection_SenderMemberId_Status_SentOnUtc",
                schema: "dbo",
                table: "raah_Connection",
                columns: new[] { "SenderMemberId", "Status", "SentOnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_raah_ConnectionHistory_ConnectionId_OccurredOnUtc",
                schema: "dbo",
                table: "raah_ConnectionHistory",
                columns: new[] { "ConnectionId", "OccurredOnUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "raah_ConnectionHistory",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "raah_Connection",
                schema: "dbo");
        }
    }
}
