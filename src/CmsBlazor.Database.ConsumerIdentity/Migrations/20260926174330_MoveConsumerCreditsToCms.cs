using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class MoveConsumerCreditsToCms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumerCreditHistories",
                schema: "consumer");

            migrationBuilder.DropTable(
                name: "ConsumerCredits",
                schema: "consumer");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsumerCredits",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumerCredits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumerCredits_AspNetUsers_ConsumerId",
                        column: x => x.ConsumerId,
                        principalSchema: "consumer",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConsumerCreditHistories",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerCreditId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    TransactionType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumerCreditHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumerCreditHistories_ConsumerCredits_ConsumerCreditId",
                        column: x => x.ConsumerCreditId,
                        principalSchema: "consumer",
                        principalTable: "ConsumerCredits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumerCreditHistories_ConsumerCreditId",
                schema: "consumer",
                table: "ConsumerCreditHistories",
                column: "ConsumerCreditId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumerCredits_ConsumerId",
                schema: "consumer",
                table: "ConsumerCredits",
                column: "ConsumerId",
                unique: true);
        }
    }
}
