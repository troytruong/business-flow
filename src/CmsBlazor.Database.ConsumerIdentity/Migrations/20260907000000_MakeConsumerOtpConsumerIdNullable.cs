using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class MakeConsumerOtpConsumerIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Registration email verification (ConsumerRegistrationVerificationService) issues an
            // OTP before any ConsumerIdentityEntity exists -- every other purpose still sets a real
            // consumer id. ConsumerId was never a foreign key (see ConsumerIdentityDbContext), so
            // this is a plain nullability widening with no relationship to update.
            migrationBuilder.AlterColumn<Guid>(
                name: "ConsumerId",
                schema: "consumer",
                table: "ConsumerOtps",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ConsumerId",
                schema: "consumer",
                table: "ConsumerOtps",
                type: "uuid",
                nullable: false,
                defaultValue: Guid.Empty,
                oldClrType: typeof(Guid?),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
