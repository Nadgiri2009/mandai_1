using MandaiSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MandaiSystem.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130173000_RelaxFeriParvanaLegacyColumns")]
    public sealed class RelaxFeriParvanaLegacyColumns : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF COL_LENGTH(N'dbo.FeriParvanaPermits', N'PermitNumber') IS NOT NULL
                   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.FeriParvanaPermits') AND name = N'PermitNumber' AND is_nullable = 0)
                    ALTER TABLE [dbo].[FeriParvanaPermits] ALTER COLUMN [PermitNumber] varchar(50) NULL;

                IF COL_LENGTH(N'dbo.FeriParvanaPermits', N'DepartmentId') IS NOT NULL
                   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.FeriParvanaPermits') AND name = N'DepartmentId' AND is_nullable = 0)
                BEGIN
                    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FeriParvanaPermits_Departments_DepartmentId')
                        ALTER TABLE [dbo].[FeriParvanaPermits] DROP CONSTRAINT [FK_FeriParvanaPermits_Departments_DepartmentId];

                    ALTER TABLE [dbo].[FeriParvanaPermits] ALTER COLUMN [DepartmentId] int NULL;
                END;

                IF COL_LENGTH(N'dbo.FeriParvanaPermits', N'LicenseType') IS NOT NULL
                   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.FeriParvanaPermits') AND name = N'LicenseType' AND is_nullable = 0)
                    ALTER TABLE [dbo].[FeriParvanaPermits] ALTER COLUMN [LicenseType] nvarchar(100) NULL;

                IF COL_LENGTH(N'dbo.FeriParvanaPermits', N'PermitDate') IS NOT NULL
                   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.FeriParvanaPermits') AND name = N'PermitDate' AND is_nullable = 0)
                    ALTER TABLE [dbo].[FeriParvanaPermits] ALTER COLUMN [PermitDate] date NULL;

                IF OBJECT_ID(N'dbo.Departments', N'U') IS NOT NULL
                   AND COL_LENGTH(N'dbo.FeriParvanaPermits', N'DepartmentId') IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FeriParvanaPermits_Departments_DepartmentId')
                    ALTER TABLE [dbo].[FeriParvanaPermits] WITH CHECK ADD CONSTRAINT [FK_FeriParvanaPermits_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([DepartmentId]);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("-- Keep the now-optional permit fields nullable so newly created permits remain valid.");
        }
    }
}
