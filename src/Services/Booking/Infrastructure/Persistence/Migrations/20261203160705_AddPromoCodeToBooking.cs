using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventBooking.Booking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPromoCodeToBooking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PromoCode",
                table: "bookings",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PromoCode",
                table: "bookings");
        }
    }
}
