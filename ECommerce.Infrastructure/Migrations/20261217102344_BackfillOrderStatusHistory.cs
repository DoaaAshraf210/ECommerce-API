using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BackfillOrderStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
        INSERT INTO OrderStatusHistory (OrderId, Status, Actor, Note, ChangedAtUtc)
        SELECT o.Id, o.Status, 0, N'Recorded when order history was introduced',
               COALESCE(o.UpdatedAt, o.CreatedAt)
        FROM Orders o
        WHERE NOT EXISTS (SELECT 1 FROM OrderStatusHistory h WHERE h.OrderId = o.Id);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DELETE FROM OrderStatusHistory WHERE Note = N'Recorded when order history was introduced';");
        }
    }
}
