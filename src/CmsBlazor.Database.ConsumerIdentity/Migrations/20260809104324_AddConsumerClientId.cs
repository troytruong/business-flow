using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class AddConsumerClientId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Backs ConsumerIdentityDbContext.GenerateNextConsumerClientIdAsync -- nextval() is
            // atomic and non-transactional in Postgres, so it's safe to call from any consumer
            // creation path with no extra locking. Bounded to 6 digits with CYCLE so the formatted
            // ClientId ("ATS-{timestamp}-{6 digits}") never grows past 6 digits in that segment,
            // for the lifetime of the app -- a collision would need 999,999+ consumers created (or
            // backfilled below) within the same calendar second, which isn't realistic for this app.
            migrationBuilder.Sql(
                "CREATE SEQUENCE consumer.\"ConsumerClientIdSequence\" AS bigint INCREMENT BY 1 MINVALUE 1 MAXVALUE 999999 START WITH 1 CYCLE;");

            migrationBuilder.AddColumn<string>(
                name: "ClientId",
                schema: "consumer",
                table: "AspNetUsers",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            // Rows that pre-date this migration (already-registered/admin-created consumers) all
            // land on the "" default above -- give each a real, uniquely-numbered ClientId derived
            // from its own CreatedDate before the unique index below is created (which would
            // otherwise fail immediately: every pre-existing row still shares that same "" value).
            // New rows never hit this path -- they get their ClientId from
            // GenerateNextConsumerClientIdAsync before insert instead.
            migrationBuilder.Sql(
                """
                UPDATE consumer."AspNetUsers"
                SET "ClientId" = 'ATS-' || to_char("CreatedDate", 'YYYYMMDDHH24MISS') || '-' ||
                    lpad(nextval('consumer."ConsumerClientIdSequence"')::text, 6, '0')
                WHERE "ClientId" = '';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ClientId",
                schema: "consumer",
                table: "AspNetUsers",
                column: "ClientId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_ClientId",
                schema: "consumer",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ClientId",
                schema: "consumer",
                table: "AspNetUsers");

            migrationBuilder.Sql("DROP SEQUENCE IF EXISTS consumer.\"ConsumerClientIdSequence\";");
        }
    }
}
