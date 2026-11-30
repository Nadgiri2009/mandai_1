using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MandaiSystem.Infrastructure.Migrations
{
    public partial class ConfigurePheriParvanaFixedAmounts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>("FixedBaseAmount", "ReceiptTypes", type: "decimal(12,2)", nullable: true);
            migrationBuilder.AddColumn<decimal>("FixedCGSTAmount", "ReceiptTypes", type: "decimal(12,2)", nullable: true);
            migrationBuilder.AddColumn<decimal>("FixedSGSTAmount", "ReceiptTypes", type: "decimal(12,2)", nullable: true);
            migrationBuilder.AddColumn<int>("FixedAccountHeadId", "ReceiptTypes", nullable: true);

            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM AccountHeads WHERE AccountHeadName = N'फेरी परवाना शुल्क')
                    INSERT INTO AccountHeads (AccountHeadName, IsActive) VALUES (N'फेरी परवाना शुल्क', 1);

                UPDATE rt
                SET FixedBaseAmount = 4100,
                    FixedCGSTAmount = 450,
                    FixedSGSTAmount = 450,
                    FixedAccountHeadId = ah.AccountHeadId
                FROM ReceiptTypes rt
                CROSS JOIN AccountHeads ah
                WHERE rt.TypeName IN (N'Receipt', N'Pheri Parvana', N'Feri Parvana')
                  AND ah.AccountHeadName = N'फेरी परवाना शुल्क';");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn("FixedBaseAmount", "ReceiptTypes");
            migrationBuilder.DropColumn("FixedCGSTAmount", "ReceiptTypes");
            migrationBuilder.DropColumn("FixedSGSTAmount", "ReceiptTypes");
            migrationBuilder.DropColumn("FixedAccountHeadId", "ReceiptTypes");
        }
    }
}
