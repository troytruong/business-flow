using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Campaigns",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Description = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    CurrencyCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    FunderId = table.Column<Guid>(type: "uuid", nullable: false),
                    FunderType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FunderFullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MaxRedemptions = table.Column<int>(type: "integer", nullable: true),
                    IssuedRedemptions = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaigns", x => x.Id);
                    table.CheckConstraint("CK_Campaigns_EndsAt_AfterStartsAt", "\"EndsAt\" IS NULL OR \"EndsAt\" > \"StartsAt\"");
                    table.CheckConstraint("CK_Campaigns_FunderType_BackOfficeUser", "\"FunderType\" = 'BackOfficeUser'");
                    table.CheckConstraint("CK_Campaigns_IssuedRedemptions_WithinLimit", "\"IssuedRedemptions\" >= 0 AND (\"MaxRedemptions\" IS NULL OR \"IssuedRedemptions\" <= \"MaxRedemptions\")");
                    table.CheckConstraint("CK_Campaigns_MaxRedemptions_Positive", "\"MaxRedemptions\" IS NULL OR \"MaxRedemptions\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "CampaignTriggerCursors",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TriggerType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DiscoveredUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignTriggerCursors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CampaignTriggerEvents",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TriggerType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConsumerFullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Facts = table.Column<string>(type: "jsonb", nullable: true),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    EvaluatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignTriggerEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CampaignRules",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TriggerType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignRules", x => x.Id);
                    table.CheckConstraint("CK_CampaignRules_Priority_Positive", "\"Priority\" > 0");
                    table.ForeignKey(
                        name: "FK_CampaignRules_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalSchema: "cms",
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CampaignStatusHistories",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignStatusHistories_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalSchema: "cms",
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CampaignRewardEvents",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RewardType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Points = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OncePerConsumer = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignRewardEvents", x => x.Id);
                    table.CheckConstraint("CK_CampaignRewardEvents_Points_WholePositive", "\"Points\" > 0 AND \"Points\" = trunc(\"Points\")");
                    table.ForeignKey(
                        name: "FK_CampaignRewardEvents_CampaignRules_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "cms",
                        principalTable: "CampaignRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CampaignRuleConditions",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    Field = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Operator = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Value = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CampaignRuleConditions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CampaignRuleConditions_CampaignRules_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "cms",
                        principalTable: "CampaignRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RewardRedemptions",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CampaignId = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    RewardEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    TriggerEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConsumerFullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Points = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DeclineReason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    OncePerConsumerId = table.Column<Guid>(type: "uuid", nullable: true),
                    OncePerConsumerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IssuedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                    GrantedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardRedemptions", x => x.Id);
                    table.CheckConstraint("CK_RewardRedemptions_Granted_HasTransaction", "(\"Status\" = 'Granted') = (\"TransactionId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_CampaignRewardEvents_RewardEventId",
                        column: x => x.RewardEventId,
                        principalSchema: "cms",
                        principalTable: "CampaignRewardEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_CampaignRules_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "cms",
                        principalTable: "CampaignRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_CampaignTriggerEvents_TriggerEventId",
                        column: x => x.TriggerEventId,
                        principalSchema: "cms",
                        principalTable: "CampaignTriggerEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Campaigns_CampaignId",
                        column: x => x.CampaignId,
                        principalSchema: "cms",
                        principalTable: "Campaigns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RewardRedemptions_Transactions_TransactionId",
                        column: x => x.TransactionId,
                        principalSchema: "cms",
                        principalTable: "Transactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignRewardEvents_RuleId",
                schema: "cms",
                table: "CampaignRewardEvents",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignRuleConditions_RuleId",
                schema: "cms",
                table: "CampaignRuleConditions",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignRules_CampaignId_Priority",
                schema: "cms",
                table: "CampaignRules",
                columns: new[] { "CampaignId", "Priority" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_Code",
                schema: "cms",
                table: "Campaigns",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_Status",
                schema: "cms",
                table: "Campaigns",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CampaignStatusHistories_CampaignId_ChangedAt",
                schema: "cms",
                table: "CampaignStatusHistories",
                columns: new[] { "CampaignId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTriggerCursors_TriggerType",
                schema: "cms",
                table: "CampaignTriggerCursors",
                column: "TriggerType",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTriggerEvents_Status_OccurredAt",
                schema: "cms",
                table: "CampaignTriggerEvents",
                columns: new[] { "Status", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CampaignTriggerEvents_TriggerType_SourceId",
                schema: "cms",
                table: "CampaignTriggerEvents",
                columns: new[] { "TriggerType", "SourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_CampaignId_Status",
                schema: "cms",
                table: "RewardRedemptions",
                columns: new[] { "CampaignId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_ConsumerId",
                schema: "cms",
                table: "RewardRedemptions",
                column: "ConsumerId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RewardEventId_OncePerConsumerEmail",
                schema: "cms",
                table: "RewardRedemptions",
                columns: new[] { "RewardEventId", "OncePerConsumerEmail" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RewardEventId_OncePerConsumerId",
                schema: "cms",
                table: "RewardRedemptions",
                columns: new[] { "RewardEventId", "OncePerConsumerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RewardEventId_TriggerEventId",
                schema: "cms",
                table: "RewardRedemptions",
                columns: new[] { "RewardEventId", "TriggerEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_RuleId",
                schema: "cms",
                table: "RewardRedemptions",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_TransactionId",
                schema: "cms",
                table: "RewardRedemptions",
                column: "TransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardRedemptions_TriggerEventId",
                schema: "cms",
                table: "RewardRedemptions",
                column: "TriggerEventId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CampaignRuleConditions",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "CampaignStatusHistories",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "CampaignTriggerCursors",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "RewardRedemptions",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "CampaignRewardEvents",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "CampaignTriggerEvents",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "CampaignRules",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "Campaigns",
                schema: "cms");
        }
    }
}
