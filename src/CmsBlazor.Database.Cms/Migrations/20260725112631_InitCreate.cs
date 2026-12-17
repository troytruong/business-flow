using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class InitCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "cms");

            migrationBuilder.CreateTable(
                name: "ChangedTrackings",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TableName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ChangeType = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OriginalValues = table.Column<string>(type: "text", nullable: true),
                    ChangedValues = table.Column<string>(type: "text", nullable: true),
                    ChangedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangedTrackings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Estimations",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerFullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConsumerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsFavourite = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estimations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Files",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                    BlobName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastChangedTrackingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Files", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pages",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Slug = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastChangedTrackingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RegistrationGroups",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegistrationGroupNumber = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    RegistrationGroupName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupportCatalogueImports",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    BlobName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TotalRowCount = table.Column<int>(type: "integer", nullable: false),
                    SucceededRowCount = table.Column<int>(type: "integer", nullable: false),
                    FailedRowCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportCatalogueImports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupportCategories",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportCategoryNumber = table.Column<int>(type: "integer", nullable: false),
                    SupportCategoryName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SupportCategoryNamePace = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupportItems",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportItemNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SupportItemName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    RegistrationGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportCategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Unit = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequiresQuote = table.Column<bool>(type: "boolean", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CatalogueStatus = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    NonFaceToFaceProvision = table.Column<bool>(type: "boolean", nullable: true),
                    ProviderTravel = table.Column<bool>(type: "boolean", nullable: true),
                    ShortNoticeCancellations = table.Column<bool>(type: "boolean", nullable: true),
                    NdiaRequestedReports = table.Column<bool>(type: "boolean", nullable: true),
                    IrregularSilSupports = table.Column<bool>(type: "boolean", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    LastChangedTrackingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportItems_RegistrationGroups_RegistrationGroupId",
                        column: x => x.RegistrationGroupId,
                        principalSchema: "cms",
                        principalTable: "RegistrationGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SupportItems_SupportCategories_SupportCategoryId",
                        column: x => x.SupportCategoryId,
                        principalSchema: "cms",
                        principalTable: "SupportCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SupportItemPrices",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Jurisdiction = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PriceLimit = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupportItemPrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupportItemPrices_SupportItems_SupportItemId",
                        column: x => x.SupportItemId,
                        principalSchema: "cms",
                        principalTable: "SupportItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EstimationSupportItemPrices",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstimationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LiveSupportItemPriceId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportItemNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Jurisdiction = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PriceLimit = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    Subtotal = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstimationSupportItemPrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EstimationSupportItemPrices_Estimations_EstimationId",
                        column: x => x.EstimationId,
                        principalSchema: "cms",
                        principalTable: "Estimations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EstimationSupportItemPrices_SupportItemPrices_LiveSupportIt~",
                        column: x => x.LiveSupportItemPriceId,
                        principalSchema: "cms",
                        principalTable: "SupportItemPrices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChangedTrackings_EntityId",
                schema: "cms",
                table: "ChangedTrackings",
                column: "EntityId");

            migrationBuilder.CreateIndex(
                name: "IX_Estimations_ConsumerId",
                schema: "cms",
                table: "Estimations",
                column: "ConsumerId");

            migrationBuilder.CreateIndex(
                name: "IX_EstimationSupportItemPrices_EstimationId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                column: "EstimationId");

            migrationBuilder.CreateIndex(
                name: "IX_EstimationSupportItemPrices_LiveSupportItemPriceId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                column: "LiveSupportItemPriceId");

            migrationBuilder.CreateIndex(
                name: "IX_Files_BlobName",
                schema: "cms",
                table: "Files",
                column: "BlobName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pages_Slug",
                schema: "cms",
                table: "Pages",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationGroups_RegistrationGroupNumber",
                schema: "cms",
                table: "RegistrationGroups",
                column: "RegistrationGroupNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportCatalogueImports_BlobName",
                schema: "cms",
                table: "SupportCatalogueImports",
                column: "BlobName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportCategories_SupportCategoryNumber",
                schema: "cms",
                table: "SupportCategories",
                column: "SupportCategoryNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportItemPrices_SupportItemId_Jurisdiction",
                schema: "cms",
                table: "SupportItemPrices",
                columns: new[] { "SupportItemId", "Jurisdiction" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportItems_RegistrationGroupId",
                schema: "cms",
                table: "SupportItems",
                column: "RegistrationGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportItems_SupportCategoryId",
                schema: "cms",
                table: "SupportItems",
                column: "SupportCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportItems_SupportItemNumber",
                schema: "cms",
                table: "SupportItems",
                column: "SupportItemNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChangedTrackings",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "EstimationSupportItemPrices",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "Files",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "Pages",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "SupportCatalogueImports",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "Estimations",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "SupportItemPrices",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "SupportItems",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "RegistrationGroups",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "SupportCategories",
                schema: "cms");
        }
    }
}
