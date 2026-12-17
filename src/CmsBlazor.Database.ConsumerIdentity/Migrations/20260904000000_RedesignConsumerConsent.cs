using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class RedesignConsumerConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowAdminContact",
                schema: "consumer",
                table: "AspNetUsers");

            migrationBuilder.CreateTable(
                name: "ConsumerConsents",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsentType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumerConsents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumerConsents_AspNetUsers_ConsumerId",
                        column: x => x.ConsumerId,
                        principalSchema: "consumer",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConsumerAdminContactConsentHistories",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumerAdminContactConsentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumerAdminContactConsentHistories_AspNetUsers_ConsumerId",
                        column: x => x.ConsumerId,
                        principalSchema: "consumer",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConsumerPrivacyPolicyConsentHistories",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumerPrivacyPolicyConsentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumerPrivacyPolicyConsentHistories_AspNetUsers_ConsumerId",
                        column: x => x.ConsumerId,
                        principalSchema: "consumer",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumerConsents_ConsumerId_ConsentType",
                schema: "consumer",
                table: "ConsumerConsents",
                columns: new[] { "ConsumerId", "ConsentType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConsumerAdminContactConsentHistories_ConsumerId",
                schema: "consumer",
                table: "ConsumerAdminContactConsentHistories",
                column: "ConsumerId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumerPrivacyPolicyConsentHistories_ConsumerId",
                schema: "consumer",
                table: "ConsumerPrivacyPolicyConsentHistories",
                column: "ConsumerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumerConsents",
                schema: "consumer");

            migrationBuilder.DropTable(
                name: "ConsumerAdminContactConsentHistories",
                schema: "consumer");

            migrationBuilder.DropTable(
                name: "ConsumerPrivacyPolicyConsentHistories",
                schema: "consumer");

            migrationBuilder.AddColumn<bool>(
                name: "AllowAdminContact",
                schema: "consumer",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
