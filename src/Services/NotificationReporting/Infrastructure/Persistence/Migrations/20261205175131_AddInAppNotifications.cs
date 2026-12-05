using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBooking.NotificationReporting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInAppNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Body",
                table: "notification_deliveries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsRead",
                table: "notification_deliveries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReadAt",
                table: "notification_deliveries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Subject",
                table: "notification_deliveries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_notification_deliveries_RecipientUserId_Channel_IsRead",
                table: "notification_deliveries",
                columns: new[] { "RecipientUserId", "Channel", "IsRead" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_notification_deliveries_RecipientUserId_Channel_IsRead",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "Body",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "IsRead",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "ReadAt",
                table: "notification_deliveries");

            migrationBuilder.DropColumn(
                name: "Subject",
                table: "notification_deliveries");
        }
    }
}
