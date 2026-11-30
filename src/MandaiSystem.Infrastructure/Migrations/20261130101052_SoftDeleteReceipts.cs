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
            migrationBuilder.Sql(@"
                IF COL_LENGTH(N'dbo.Users', N'Email') IS NULL
                    ALTER TABLE [dbo].[Users] ADD [Email] nvarchar(150) NULL;

                IF COL_LENGTH(N'dbo.ReceiptTypes', N'FixedAccountHeadId') IS NULL
                    ALTER TABLE [dbo].[ReceiptTypes] ADD [FixedAccountHeadId] int NULL;
                IF COL_LENGTH(N'dbo.ReceiptTypes', N'FixedBaseAmount') IS NULL
                    ALTER TABLE [dbo].[ReceiptTypes] ADD [FixedBaseAmount] decimal(12,2) NULL;
                IF COL_LENGTH(N'dbo.ReceiptTypes', N'FixedCGSTAmount') IS NULL
                    ALTER TABLE [dbo].[ReceiptTypes] ADD [FixedCGSTAmount] decimal(12,2) NULL;
                IF COL_LENGTH(N'dbo.ReceiptTypes', N'FixedSGSTAmount') IS NULL
                    ALTER TABLE [dbo].[ReceiptTypes] ADD [FixedSGSTAmount] decimal(12,2) NULL;

                IF COL_LENGTH(N'dbo.Receipts', N'AccountHeadId') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [AccountHeadId] int NULL;
                IF COL_LENGTH(N'dbo.Receipts', N'ApplicantAddress') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [ApplicantAddress] nvarchar(500) NULL;
                IF COL_LENGTH(N'dbo.Receipts', N'DeletedAt') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [DeletedAt] datetime2 NULL;
                IF COL_LENGTH(N'dbo.Receipts', N'DepartmentId') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [DepartmentId] int NULL;
                IF COL_LENGTH(N'dbo.Receipts', N'FeriParvanaPermitId') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [FeriParvanaPermitId] bigint NULL;
                IF COL_LENGTH(N'dbo.Receipts', N'IsDeleted') IS NULL
                    ALTER TABLE [dbo].[Receipts] ADD [IsDeleted] bit NOT NULL CONSTRAINT [DF_Receipts_IsDeleted] DEFAULT (0);

                IF OBJECT_ID(N'dbo.AccountHeads', N'U') IS NULL
                    CREATE TABLE [dbo].[AccountHeads] (
                        [AccountHeadId] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AccountHeads] PRIMARY KEY,
                        [AccountHeadName] nvarchar(150) NOT NULL,
                        [IsActive] bit NOT NULL
                    );

                IF OBJECT_ID(N'dbo.Departments', N'U') IS NULL
                    CREATE TABLE [dbo].[Departments] (
                        [DepartmentId] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Departments] PRIMARY KEY,
                        [DepartmentName] nvarchar(150) NOT NULL,
                        [IsActive] bit NOT NULL
                    );

                IF OBJECT_ID(N'dbo.ReceiptDetails', N'U') IS NULL
                    CREATE TABLE [dbo].[ReceiptDetails] (
                        [ReceiptDetailId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ReceiptDetails] PRIMARY KEY,
                        [ReceiptId] bigint NOT NULL,
                        [AccountHeadId] int NOT NULL,
                        [Particulars] nvarchar(300) NOT NULL,
                        [Amount] decimal(18,2) NOT NULL
                    );

                IF OBJECT_ID(N'dbo.FeriParvanaPermits', N'U') IS NULL
                    CREATE TABLE [dbo].[FeriParvanaPermits] (
                        [PermitId] bigint IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FeriParvanaPermits] PRIMARY KEY,
                        [PermitNumber] nvarchar(50) NULL,
                        [CustomerId] int NOT NULL,
                        [MarketId] int NOT NULL,
                        [DepartmentId] int NULL,
                        [LicenseType] nvarchar(100) NULL,
                        [SectionReference] nvarchar(100) NULL,
                        [BusinessType] nvarchar(150) NULL,
                        [LicenseValidFrom] datetime2 NOT NULL,
                        [LicenseValidTo] datetime2 NOT NULL,
                        [Status] nvarchar(20) NOT NULL
                    );

                IF NOT EXISTS (SELECT 1 FROM [dbo].[AccountHeads] WHERE [AccountHeadName] = N'फेरी परवाना शुल्क')
                    INSERT INTO [dbo].[AccountHeads] ([AccountHeadName], [IsActive]) VALUES (N'फेरी परवाना शुल्क', 1);

                UPDATE rt
                SET [FixedBaseAmount] = 4100,
                    [FixedCGSTAmount] = 450,
                    [FixedSGSTAmount] = 450,
                    [FixedAccountHeadId] = ah.[AccountHeadId]
                FROM [dbo].[ReceiptTypes] rt
                CROSS JOIN [dbo].[AccountHeads] ah
                WHERE rt.[TypeName] IN (N'Receipt', N'Pheri Parvana', N'Feri Parvana')
                  AND ah.[AccountHeadName] = N'फेरी परवाना शुल्क';

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Receipts_AccountHeadId' AND [object_id] = OBJECT_ID(N'dbo.Receipts'))
                    CREATE INDEX [IX_Receipts_AccountHeadId] ON [dbo].[Receipts] ([AccountHeadId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Receipts_DepartmentId' AND [object_id] = OBJECT_ID(N'dbo.Receipts'))
                    CREATE INDEX [IX_Receipts_DepartmentId] ON [dbo].[Receipts] ([DepartmentId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Receipts_FeriParvanaPermitId' AND [object_id] = OBJECT_ID(N'dbo.Receipts'))
                    CREATE INDEX [IX_Receipts_FeriParvanaPermitId] ON [dbo].[Receipts] ([FeriParvanaPermitId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_AccountHeads_AccountHeadName' AND [object_id] = OBJECT_ID(N'dbo.AccountHeads'))
                    CREATE UNIQUE INDEX [IX_AccountHeads_AccountHeadName] ON [dbo].[AccountHeads] ([AccountHeadName]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_Departments_DepartmentName' AND [object_id] = OBJECT_ID(N'dbo.Departments'))
                    CREATE UNIQUE INDEX [IX_Departments_DepartmentName] ON [dbo].[Departments] ([DepartmentName]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FeriParvanaPermits_CustomerId' AND [object_id] = OBJECT_ID(N'dbo.FeriParvanaPermits'))
                    CREATE INDEX [IX_FeriParvanaPermits_CustomerId] ON [dbo].[FeriParvanaPermits] ([CustomerId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FeriParvanaPermits_DepartmentId' AND [object_id] = OBJECT_ID(N'dbo.FeriParvanaPermits'))
                    CREATE INDEX [IX_FeriParvanaPermits_DepartmentId] ON [dbo].[FeriParvanaPermits] ([DepartmentId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_FeriParvanaPermits_MarketId' AND [object_id] = OBJECT_ID(N'dbo.FeriParvanaPermits'))
                    CREATE INDEX [IX_FeriParvanaPermits_MarketId] ON [dbo].[FeriParvanaPermits] ([MarketId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ReceiptDetails_AccountHeadId' AND [object_id] = OBJECT_ID(N'dbo.ReceiptDetails'))
                    CREATE INDEX [IX_ReceiptDetails_AccountHeadId] ON [dbo].[ReceiptDetails] ([AccountHeadId]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_ReceiptDetails_ReceiptId' AND [object_id] = OBJECT_ID(N'dbo.ReceiptDetails'))
                    CREATE INDEX [IX_ReceiptDetails_ReceiptId] ON [dbo].[ReceiptDetails] ([ReceiptId]);

                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_ReceiptDetails_AccountHeads_AccountHeadId')
                    ALTER TABLE [dbo].[ReceiptDetails] WITH CHECK ADD CONSTRAINT [FK_ReceiptDetails_AccountHeads_AccountHeadId]
                        FOREIGN KEY ([AccountHeadId]) REFERENCES [dbo].[AccountHeads] ([AccountHeadId]);
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_ReceiptDetails_Receipts_ReceiptId')
                    ALTER TABLE [dbo].[ReceiptDetails] WITH CHECK ADD CONSTRAINT [FK_ReceiptDetails_Receipts_ReceiptId]
                        FOREIGN KEY ([ReceiptId]) REFERENCES [dbo].[Receipts] ([ReceiptId]) ON DELETE CASCADE;
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_FeriParvanaPermits_Customers_CustomerId')
                    ALTER TABLE [dbo].[FeriParvanaPermits] WITH CHECK ADD CONSTRAINT [FK_FeriParvanaPermits_Customers_CustomerId]
                        FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers] ([CustomerId]) ON DELETE CASCADE;
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_FeriParvanaPermits_Departments_DepartmentId')
                    ALTER TABLE [dbo].[FeriParvanaPermits] WITH CHECK ADD CONSTRAINT [FK_FeriParvanaPermits_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([DepartmentId]);
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_FeriParvanaPermits_Markets_MarketId')
                    ALTER TABLE [dbo].[FeriParvanaPermits] WITH CHECK ADD CONSTRAINT [FK_FeriParvanaPermits_Markets_MarketId]
                        FOREIGN KEY ([MarketId]) REFERENCES [dbo].[Markets] ([MarketId]) ON DELETE CASCADE;
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_Receipts_AccountHeads_AccountHeadId')
                    ALTER TABLE [dbo].[Receipts] WITH CHECK ADD CONSTRAINT [FK_Receipts_AccountHeads_AccountHeadId]
                        FOREIGN KEY ([AccountHeadId]) REFERENCES [dbo].[AccountHeads] ([AccountHeadId]);
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_Receipts_Departments_DepartmentId')
                    ALTER TABLE [dbo].[Receipts] WITH CHECK ADD CONSTRAINT [FK_Receipts_Departments_DepartmentId]
                        FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments] ([DepartmentId]);
                IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_Receipts_FeriParvanaPermits_FeriParvanaPermitId')
                    ALTER TABLE [dbo].[Receipts] WITH CHECK ADD CONSTRAINT [FK_Receipts_FeriParvanaPermits_FeriParvanaPermitId]
                        FOREIGN KEY ([FeriParvanaPermitId]) REFERENCES [dbo].[FeriParvanaPermits] ([PermitId]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("-- This migration reconciles schema already present outside EF history; retain it on rollback.");
        }
    }
}
