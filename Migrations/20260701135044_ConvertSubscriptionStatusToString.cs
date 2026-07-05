using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SubscriptionManager.Api.Migrations
{
    /// <inheritdoc />
    public partial class ConvertSubscriptionStatusToString : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Convert existing boolean values to string enum names before altering the column type
            // In PostgreSQL, boolean true mapped to Active, false mapped to Expired
            migrationBuilder.Sql(
                """
                ALTER TABLE subscriptions
                ALTER COLUMN status TYPE text
                USING CASE
                    WHEN status = true THEN 'Active'
                    WHEN status = false THEN 'Expired'
                    ELSE 'Active'
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "status",
                table: "subscriptions",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");
        }
    }
}
