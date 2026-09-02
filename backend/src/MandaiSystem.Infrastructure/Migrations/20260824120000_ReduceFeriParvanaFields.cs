using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MandaiSystem.Infrastructure.Migrations
{
    [Migration("20260824120000_ReduceFeriParvanaFields")]
    public partial class ReduceFeriParvanaFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>("PermitNumber", "FeriParvanaPermits", "varchar(50)", nullable: true);
            migrationBuilder.AlterColumn<int>("DepartmentId", "FeriParvanaPermits", nullable: true);
            migrationBuilder.AlterColumn<string>("LicenseType", "FeriParvanaPermits", "nvarchar(100)", nullable: true);
            migrationBuilder.AlterColumn<DateTime>("PermitDate", "FeriParvanaPermits", "date", nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>("PermitNumber", "FeriParvanaPermits", "varchar(50)", nullable: false);
            migrationBuilder.AlterColumn<int>("DepartmentId", "FeriParvanaPermits", nullable: false);
            migrationBuilder.AlterColumn<string>("LicenseType", "FeriParvanaPermits", "nvarchar(100)", nullable: false);
            migrationBuilder.AlterColumn<DateTime>("PermitDate", "FeriParvanaPermits", "date", nullable: false);
        }
    }
}
