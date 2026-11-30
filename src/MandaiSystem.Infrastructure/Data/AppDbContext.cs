using Microsoft.EntityFrameworkCore;
using MandaiSystem.Domain.Entities;

namespace MandaiSystem.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<User> Users => Set<User>();
        public DbSet<EmployeeMarketAssignment> EmployeeMarketAssignments => Set<EmployeeMarketAssignment>();
        public DbSet<Market> Markets => Set<Market>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<ReceiptType> ReceiptTypes => Set<ReceiptType>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<AccountHead> AccountHeads => Set<AccountHead>();
        public DbSet<FeriParvanaPermit> FeriParvanaPermits => Set<FeriParvanaPermit>();
        public DbSet<ReceiptDetail> ReceiptDetails => Set<ReceiptDetail>();
        public DbSet<BusinessType> BusinessTypes => Set<BusinessType>();
        public DbSet<EducationType> EducationTypes => Set<EducationType>();
        public DbSet<PropertyDetail> PropertyDetails => Set<PropertyDetail>();
        public DbSet<GSTConfiguration> GSTConfigurations => Set<GSTConfiguration>();
        public DbSet<RateCard> RateCards => Set<RateCard>();
        public DbSet<Receipt> Receipts => Set<Receipt>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<SmsTemplate> SmsTemplates => Set<SmsTemplate>();
        public DbSet<SmsLog> SmsLogs => Set<SmsLog>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
        public DbSet<ReceiptSequence> ReceiptSequences => Set<ReceiptSequence>();
        public DbSet<OtaMaster> OtaMasters => Set<OtaMaster>();
        public DbSet<GaleMaster> GaleMasters => Set<GaleMaster>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            // ---- Roles / Users ----
            b.Entity<Role>(e =>
            {
                e.ToTable("Roles");
                e.HasKey(x => x.RoleId);
                e.Property(x => x.RoleName).HasMaxLength(50).IsRequired();
                e.HasIndex(x => x.RoleName).IsUnique();
            });

            b.Entity<User>(e =>
            {
                e.ToTable("Users");
                e.HasKey(x => x.UserId);
                e.Property(x => x.MobileNumber).HasMaxLength(10).IsRequired();
                e.HasIndex(x => x.MobileNumber).IsUnique();
                e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
                e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
                e.Property(x => x.Email).HasMaxLength(150);
                e.HasOne(x => x.Role).WithMany(r => r.Users).HasForeignKey(x => x.RoleId);
            });

            b.Entity<EmployeeMarketAssignment>(e =>
            {
                e.ToTable("EmployeeMarketAssignment");
                e.HasKey(x => x.Id);
                e.HasOne(x => x.User).WithMany(u => u.MarketAssignments).HasForeignKey(x => x.UserId);
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
                e.HasIndex(x => new { x.UserId, x.AssignedTo });
            });

            // ---- Markets ----
            b.Entity<Market>(e =>
            {
                e.ToTable("Markets");
                e.HasKey(x => x.MarketId);
                e.Property(x => x.MarketCode).HasMaxLength(10).IsRequired();
                e.HasIndex(x => x.MarketCode).IsUnique();
                e.Property(x => x.MarketName).HasMaxLength(150).IsRequired();
            });

            // ---- Customers / Property ----
            b.Entity<Customer>(e =>
            {
                e.ToTable("Customers");
                e.HasKey(x => x.CustomerId);
                e.Property(x => x.MobileNumber).HasMaxLength(10).IsRequired();
                e.HasIndex(x => x.MobileNumber).IsUnique();
                e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            });

            b.Entity<ReceiptType>(e =>
            {
                e.ToTable("ReceiptTypes");
                e.HasKey(x => x.ReceiptTypeId);
                e.Property(x => x.TypeName).HasMaxLength(50).IsRequired();
                e.Property(x => x.FixedBaseAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.FixedCGSTAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.FixedSGSTAmount).HasColumnType("decimal(12,2)");
                e.HasIndex(x => x.TypeName).IsUnique();
            });

            b.Entity<Department>(e =>
            {
                e.ToTable("Departments"); e.HasKey(x => x.DepartmentId);
                e.Property(x => x.DepartmentName).HasMaxLength(150).IsRequired();
                e.HasIndex(x => x.DepartmentName).IsUnique();
            });

            b.Entity<AccountHead>(e =>
            {
                e.ToTable("AccountHeads"); e.HasKey(x => x.AccountHeadId);
                e.Property(x => x.AccountHeadName).HasMaxLength(150).IsRequired();
                e.HasIndex(x => x.AccountHeadName).IsUnique();
            });

            b.Entity<FeriParvanaPermit>(e =>
            {
                e.ToTable("FeriParvanaPermits"); e.HasKey(x => x.PermitId);
                e.Property(x => x.PermitNumber).HasMaxLength(50);
                e.Property(x => x.LicenseType).HasMaxLength(100);
                e.Property(x => x.SectionReference).HasMaxLength(100);
                e.Property(x => x.BusinessType).HasMaxLength(150);
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
                e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId);
                e.Property(x => x.DateFrom).HasColumnName("LicenseValidFrom");
                e.Property(x => x.DateTo).HasColumnName("LicenseValidTo");
            });

            b.Entity<BusinessType>(e =>
            {
                e.ToTable("BusinessTypes");
                e.HasKey(x => x.BusinessTypeId);
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            });

            b.Entity<EducationType>(e =>
            {
                e.ToTable("EducationTypes");
                e.HasKey(x => x.EducationTypeId);
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            });

            b.Entity<PropertyDetail>(e =>
            {
                e.ToTable("PropertyDetails");
                e.HasKey(x => x.PropertyId);
                e.Property(x => x.OtaGaleNo).HasMaxLength(30).IsRequired();
                e.Property(x => x.UnitSevakar).HasColumnType("decimal(10,2)");
                e.HasOne(x => x.Customer).WithMany(c => c.Properties).HasForeignKey(x => x.CustomerId);
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
                e.HasOne(x => x.BusinessType).WithMany().HasForeignKey(x => x.BusinessTypeId);
                e.HasOne(x => x.EducationType).WithMany().HasForeignKey(x => x.EducationTypeId);
                e.HasIndex(x => new { x.MarketId, x.OtaGaleNo }).IsUnique();
            });

            // ---- GST / Rate Card (effective-dated, never hardcoded) ----
            b.Entity<GSTConfiguration>(e =>
            {
                e.ToTable("GSTConfiguration");
                e.HasKey(x => x.ConfigId);
                e.Property(x => x.CGSTPercent).HasColumnType("decimal(5,2)");
                e.Property(x => x.SGSTPercent).HasColumnType("decimal(5,2)");
                e.Property(x => x.ParvanaFeeAmount).HasColumnType("decimal(10,2)");
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
            });

            b.Entity<RateCard>(e =>
            {
                e.ToTable("RateCard");
                e.HasKey(x => x.RateCardId);
                e.Property(x => x.UnitType).HasMaxLength(20).IsRequired();
                e.Property(x => x.Rate).HasColumnType("decimal(12,2)");
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
                e.HasOne(x => x.ReceiptType).WithMany().HasForeignKey(x => x.ReceiptTypeId);
            });

            // ---- Receipts ----
            b.Entity<Receipt>(e =>
            {
                e.ToTable("Receipts");
                e.HasKey(x => x.ReceiptId);
                e.Property(x => x.ReceiptNumber).HasMaxLength(30).IsRequired();
                e.HasIndex(x => x.ReceiptNumber).IsUnique();
                e.Property(x => x.FinancialYear).HasMaxLength(7).IsRequired();
                e.Property(x => x.BaseAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.CGSTAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.SGSTAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.ParvanaFeeAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.TotalAmount).HasColumnType("decimal(12,2)");
                e.Property(x => x.AmountInWords).HasMaxLength(300).IsRequired();
                e.Property(x => x.PaymentMode).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
                e.Property(x => x.IsDeleted).HasDefaultValue(false);
                e.HasQueryFilter(x => !x.IsDeleted);
                e.HasOne(x => x.Market).WithMany().HasForeignKey(x => x.MarketId);
                e.HasOne(x => x.ReceiptType).WithMany().HasForeignKey(x => x.ReceiptTypeId);
                e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
                e.HasOne(x => x.Property).WithMany().HasForeignKey(x => x.PropertyId);
                e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeUserId);
                e.HasOne(x => x.FeriParvanaPermit).WithMany().HasForeignKey(x => x.FeriParvanaPermitId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.AccountHead).WithMany().HasForeignKey(x => x.AccountHeadId).OnDelete(DeleteBehavior.Restrict);
                e.Property(x => x.ApplicantAddress).HasMaxLength(500);
                // CreditNoteRefId is a same-table pointer (void receipt -> its
                // credit note) with NO database-level foreign key - see the
                // comment in database/schema.sql for why. Map it as a plain
                // scalar so EF Core never tries to infer a self-referencing
                // relationship/constraint from convention.
                e.Property(x => x.CreditNoteRefId);
                e.HasIndex(x => new { x.IssueDate, x.MarketId });
                e.HasIndex(x => new { x.EmployeeUserId, x.IssueDate });
                e.HasIndex(x => x.Status);
                e.HasIndex(x => x.CreditNoteRefId);
            });

            b.Entity<ReceiptDetail>(e =>
            {
                e.ToTable("ReceiptDetails"); e.HasKey(x => x.ReceiptDetailId);
                e.Property(x => x.Particulars).HasMaxLength(300).IsRequired();
                e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                e.HasOne(x => x.Receipt).WithMany(r => r.Details).HasForeignKey(x => x.ReceiptId);
                e.HasOne(x => x.AccountHead).WithMany().HasForeignKey(x => x.AccountHeadId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.ReceiptId);
                e.HasQueryFilter(x => !x.Receipt.IsDeleted);
            });

            b.Entity<Payment>(e =>
            {
                e.ToTable("Payments");
                e.HasKey(x => x.PaymentId);
                e.Property(x => x.Amount).HasColumnType("decimal(12,2)");
                e.HasOne(x => x.Receipt).WithOne(r => r.Payment).HasForeignKey<Payment>(x => x.ReceiptId);
                e.Property(x => x.Gateway).HasMaxLength(50).IsRequired();
                e.Property(x => x.TransactionId).HasMaxLength(100).IsRequired();
                e.HasQueryFilter(x => !x.Receipt.IsDeleted);
            });

            b.Entity<SmsTemplate>(e =>
            {
                e.ToTable("SmsTemplates");
                e.HasKey(x => x.TemplateId);
            });

            b.Entity<SmsLog>(e =>
            {
                e.ToTable("SmsLogs");
                e.HasKey(x => x.SmsLogId);
                e.HasOne(x => x.Receipt).WithMany(r => r.SmsLogs).HasForeignKey(x => x.ReceiptId);
                e.HasOne(x => x.Template).WithMany().HasForeignKey(x => x.TemplateId);
            });

            b.Entity<AuditLog>(e =>
            {
                e.ToTable("AuditLogs");
                e.HasKey(x => x.AuditLogId);
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
                e.HasIndex(x => new { x.EntityType, x.EntityId });
            });

            b.Entity<LoginHistory>(e =>
            {
                e.ToTable("LoginHistory");
                e.HasKey(x => x.LoginHistoryId);
            });

            b.Entity<RefreshToken>(e =>
            {
                e.ToTable("RefreshTokens");
                e.HasKey(x => x.RefreshTokenId);
                e.Property(x => x.Token).HasMaxLength(256).IsRequired();
                e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
                e.HasIndex(x => x.Token).IsUnique();
                e.HasIndex(x => x.ExpiresAt);
            });

            b.Entity<OtpRequest>(e =>
            {
                e.ToTable("OtpRequests");
                e.HasKey(x => x.OtpId);
                e.HasIndex(x => new { x.MobileNumber, x.ExpiresAt });
            });

            b.Entity<ReceiptSequence>(e =>
            {
                e.ToTable("ReceiptSequences");
                e.HasKey(x => x.Id);
                e.HasIndex(x => new { x.MarketId, x.FinancialYear }).IsUnique();
            });

            b.Entity<OtaMaster>(e =>
            {
                e.ToTable("OtaMaster");
                e.HasKey(x => x.OtaMasterId);
                e.Property(x => x.OtaNo).HasMaxLength(50).IsRequired();
                e.Property(x => x.IsActive).HasDefaultValue(true);
                e.HasOne<Market>().WithMany().HasForeignKey(x => x.MarketId);
            });

            b.Entity<GaleMaster>(e =>
            {
                e.ToTable("GaleMaster");
                e.HasKey(x => x.GaleMasterId);
                e.Property(x => x.GaleNo).HasMaxLength(50).IsRequired();
                e.Property(x => x.IsActive).HasDefaultValue(true);
                e.HasOne<Market>().WithMany().HasForeignKey(x => x.MarketId);
            });

            // NOTE: No business/demo data is seeded here (no HasData calls).
            // Reference lookup rows (Roles, ReceiptTypes) are provisioned by
            // database/seed_reference_data.sql, run once by an operator after
            // migration - kept out of code so it's never silently re-applied
            // or shipped with fabricated values.
        }
    }
}
