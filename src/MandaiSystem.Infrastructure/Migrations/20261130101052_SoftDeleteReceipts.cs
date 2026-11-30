using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MandaiSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MarketNo",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "MarketType",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "GatewayMetaJson",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "GatewayOrderId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "GatewayPaymentId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "GatewaySignature",
                table: "Payments");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Users",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FixedAccountHeadId",
                table: "ReceiptTypes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedBaseAmount",
                table: "ReceiptTypes",
                type: "decimal(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedCGSTAmount",
                table: "ReceiptTypes",
                type: "decimal(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FixedSGSTAmount",
                table: "ReceiptTypes",
                type: "decimal(12,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccountHeadId",
                table: "Receipts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApplicantAddress",
                table: "Receipts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Receipts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "Receipts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FeriParvanaPermitId",
                table: "Receipts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Receipts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AccountHeads",
                columns: table => new
                {
                    AccountHeadId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountHeadName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountHeads", x => x.AccountHeadId);
                });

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

            migrationBuilder.CreateTable(
                name: "Departments",
                columns: table => new
                {
                    DepartmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.DepartmentId);
                });

            migrationBuilder.CreateTable(
                name: "ReceiptDetails",
                columns: table => new
                {
                    ReceiptDetailId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReceiptId = table.Column<long>(type: "bigint", nullable: false),
                    AccountHeadId = table.Column<int>(type: "int", nullable: false),
                    Particulars = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReceiptDetails", x => x.ReceiptDetailId);
                    table.ForeignKey(
                        name: "FK_ReceiptDetails_AccountHeads_AccountHeadId",
                        column: x => x.AccountHeadId,
                        principalTable: "AccountHeads",
                        principalColumn: "AccountHeadId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReceiptDetails_Receipts_ReceiptId",
                        column: x => x.ReceiptId,
                        principalTable: "Receipts",
                        principalColumn: "ReceiptId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeriParvanaPermits",
                columns: table => new
                {
                    PermitId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PermitNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    MarketId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    LicenseType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SectionReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BusinessType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LicenseValidFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LicenseValidTo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeriParvanaPermits", x => x.PermitId);
                    table.ForeignKey(
                        name: "FK_FeriParvanaPermits_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FeriParvanaPermits_Departments_DepartmentId",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "DepartmentId");
                    table.ForeignKey(
                        name: "FK_FeriParvanaPermits_Markets_MarketId",
                        column: x => x.MarketId,
                        principalTable: "Markets",
                        principalColumn: "MarketId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_AccountHeadId",
                table: "Receipts",
                column: "AccountHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_DepartmentId",
                table: "Receipts",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Receipts_FeriParvanaPermitId",
                table: "Receipts",
                column: "FeriParvanaPermitId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountHeads_AccountHeadName",
                table: "AccountHeads",
                column: "AccountHeadName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_DepartmentName",
                table: "Departments",
                column: "DepartmentName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeriParvanaPermits_CustomerId",
                table: "FeriParvanaPermits",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_FeriParvanaPermits_DepartmentId",
                table: "FeriParvanaPermits",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FeriParvanaPermits_MarketId",
                table: "FeriParvanaPermits",
                column: "MarketId");

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptDetails_AccountHeadId",
                table: "ReceiptDetails",
                column: "AccountHeadId");

            migrationBuilder.CreateIndex(
                name: "IX_ReceiptDetails_ReceiptId",
                table: "ReceiptDetails",
                column: "ReceiptId");

            migrationBuilder.AddForeignKey(
                name: "FK_Receipts_AccountHeads_AccountHeadId",
                table: "Receipts",
                column: "AccountHeadId",
                principalTable: "AccountHeads",
                principalColumn: "AccountHeadId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Receipts_Departments_DepartmentId",
                table: "Receipts",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "DepartmentId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Receipts_FeriParvanaPermits_FeriParvanaPermitId",
                table: "Receipts",
                column: "FeriParvanaPermitId",
                principalTable: "FeriParvanaPermits",
                principalColumn: "PermitId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Receipts_AccountHeads_AccountHeadId",
                table: "Receipts");

            migrationBuilder.DropForeignKey(
                name: "FK_Receipts_Departments_DepartmentId",
                table: "Receipts");

            migrationBuilder.DropForeignKey(
                name: "FK_Receipts_FeriParvanaPermits_FeriParvanaPermitId",
                table: "Receipts");

            migrationBuilder.DropTable(
                name: "FeriParvanaPermits");

            migrationBuilder.DropTable(
                name: "ReceiptDetails");

            migrationBuilder.DropTable(
                name: "Departments");

            migrationBuilder.DropTable(
                name: "AccountHeads");

            migrationBuilder.DropIndex(
                name: "IX_Receipts_AccountHeadId",
                table: "Receipts");

            migrationBuilder.DropIndex(
                name: "IX_Receipts_DepartmentId",
                table: "Receipts");

            migrationBuilder.DropIndex(
                name: "IX_Receipts_FeriParvanaPermitId",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "FixedAccountHeadId",
                table: "ReceiptTypes");

            migrationBuilder.DropColumn(
                name: "FixedBaseAmount",
                table: "ReceiptTypes");

            migrationBuilder.DropColumn(
                name: "FixedCGSTAmount",
                table: "ReceiptTypes");

            migrationBuilder.DropColumn(
                name: "FixedSGSTAmount",
                table: "ReceiptTypes");

            migrationBuilder.DropColumn(
                name: "AccountHeadId",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "ApplicantAddress",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "FeriParvanaPermitId",
                table: "Receipts");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Receipts");

            migrationBuilder.AddColumn<string>(
                name: "MarketNo",
                table: "Receipts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MarketType",
                table: "Receipts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayMetaJson",
                table: "Payments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayOrderId",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayPaymentId",
                table: "Payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewaySignature",
                table: "Payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }
    }
}
