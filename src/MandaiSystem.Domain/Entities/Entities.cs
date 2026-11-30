using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MandaiSystem.Domain.Entities
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = default!; // SuperAdmin, Admin, Employee, Auditor
        public string? PermissionsJson { get; set; }
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class User
    {
        public int UserId { get; set; }
        public string MobileNumber { get; set; } = default!;
        [JsonIgnore]
        public string PasswordHash { get; set; } = default!;
        public int RoleId { get; set; }
        public Role Role { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string? Email { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public ICollection<EmployeeMarketAssignment> MarketAssignments { get; set; } = new List<EmployeeMarketAssignment>();
    }

    public class EmployeeMarketAssignment
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = default!;
        public int MarketId { get; set; }
        public Market Market { get; set; } = default!;
        public DateTime AssignedFrom { get; set; } = DateTime.UtcNow.Date;
        public DateTime? AssignedTo { get; set; }
    }

    public class Market
    {
        public int MarketId { get; set; }
        public string MarketCode { get; set; } = default!;
        public string MarketName { get; set; } = default!;
        public string? MarketNameMr { get; set; }
        public string? Address { get; set; }
        public string? Ward { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class Customer
    {
        public int CustomerId { get; set; }
        public string MobileNumber { get; set; } = default!;
        public string FullName { get; set; } = default!;
        public string? Email { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<PropertyDetail> Properties { get; set; } = new List<PropertyDetail>();
    }

    public class ReceiptType
    {
        public int ReceiptTypeId { get; set; }
        public string TypeName { get; set; } = default!; // Ota, Gale, Receipt
        public bool IsActive { get; set; } = true;
        public decimal? FixedBaseAmount { get; set; }
        public decimal? FixedCGSTAmount { get; set; }
        public decimal? FixedSGSTAmount { get; set; }
        public int? FixedAccountHeadId { get; set; }
    }

    public class Department
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = default!;
        public bool IsActive { get; set; } = true;
    }

    public class AccountHead
    {
        public int AccountHeadId { get; set; }
        public string AccountHeadName { get; set; } = default!;
        public bool IsActive { get; set; } = true;
    }

    public class FeriParvanaPermit
    {
        public long PermitId { get; set; }
        public string? PermitNumber { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = default!;
        public int MarketId { get; set; }
        public Market Market { get; set; } = default!;
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }
        public string? LicenseType { get; set; }
        public string? SectionReference { get; set; }
        public string? BusinessType { get; set; }
        public DateTime DateFrom { get; set; }
        public DateTime DateTo { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class BusinessType
    {
        public int BusinessTypeId { get; set; }
        public string Name { get; set; } = default!;
        public string? NameMr { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class EducationType
    {
        public int EducationTypeId { get; set; }
        public string Name { get; set; } = default!;
        public string? NameMr { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class PropertyDetail
    {
        public int PropertyId { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = default!;
        public int MarketId { get; set; }
        public Market Market { get; set; } = default!;
        public string OtaGaleNo { get; set; } = default!;
        public decimal? UnitSevakar { get; set; }
        public int? BusinessTypeId { get; set; }
        public BusinessType? BusinessType { get; set; }
        public int? EducationTypeId { get; set; }
        public EducationType? EducationType { get; set; }
        public bool IsHigherEducation { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ClosedAt { get; set; }
    }

    public class GSTConfiguration
    {
        public int ConfigId { get; set; }
        public int? MarketId { get; set; } // null = global default
        public Market? Market { get; set; }
        public decimal CGSTPercent { get; set; }
        public decimal SGSTPercent { get; set; }
        public decimal ParvanaFeeAmount { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
    }

    public class RateCard
    {
        public int RateCardId { get; set; }
        public int MarketId { get; set; }
        public Market Market { get; set; } = default!;
        public int ReceiptTypeId { get; set; }
        public ReceiptType ReceiptType { get; set; } = default!;
        public string UnitType { get; set; } = default!; // PerSqFt | Fixed
        public decimal Rate { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
    }

    public enum ReceiptStatus { Pending, Paid, Failed, Void }
    public enum PaymentMode { Cash, UPI, Card, Bank }

    public class Receipt
    {
        public long ReceiptId { get; set; }
        public string ReceiptNumber { get; set; } = default!;
        public int MarketId { get; set; }
        public Market Market { get; set; } = default!;
        public int ReceiptTypeId { get; set; }
        public ReceiptType ReceiptType { get; set; } = default!;
        public int CustomerId { get; set; }
        public Customer Customer { get; set; } = default!;
        public int PropertyId { get; set; }
        public PropertyDetail Property { get; set; } = default!;
        public int EmployeeUserId { get; set; }
        public User Employee { get; set; } = default!;
        public DateTime IssueDate { get; set; } = DateTime.UtcNow;
        public string FinancialYear { get; set; } = default!;
        public decimal BaseAmount { get; set; }
        public string? BaseAmountOverrideReason { get; set; }
        public decimal CGSTAmount { get; set; }
        public decimal SGSTAmount { get; set; }
        public decimal ParvanaFeeAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public string AmountInWords { get; set; } = default!;
        public PaymentMode PaymentMode { get; set; }
        public ReceiptStatus Status { get; set; } = ReceiptStatus.Pending;
        public string? VoidReason { get; set; }
        public int? VoidedBy { get; set; }
        public long? CreditNoteRefId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public long? FeriParvanaPermitId { get; set; }
        public FeriParvanaPermit? FeriParvanaPermit { get; set; }
        public int? DepartmentId { get; set; }
        public Department? Department { get; set; }
        public int? AccountHeadId { get; set; }
        public AccountHead? AccountHead { get; set; }
        public string? ApplicantAddress { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public ICollection<ReceiptDetail> Details { get; set; } = new List<ReceiptDetail>();
        public Payment? Payment { get; set; }
        public ICollection<SmsLog> SmsLogs { get; set; } = new List<SmsLog>();
    }

    public class ReceiptDetail
    {
        public long ReceiptDetailId { get; set; }
        public long ReceiptId { get; set; }
        public Receipt Receipt { get; set; } = default!;
        public int AccountHeadId { get; set; }
        public AccountHead AccountHead { get; set; } = default!;
        public string Particulars { get; set; } = default!;
        public decimal Amount { get; set; }
    }

    public class Payment
    {
        public int PaymentId { get; set; }
        public long ReceiptId { get; set; }
        public Receipt Receipt { get; set; } = default!;
        public string Gateway { get; set; } = default!;
        public string TransactionId { get; set; } = default!;
        public decimal Amount { get; set; }
        public string Status { get; set; } = default!; // Initiated, Success, Failed
        public string? GatewayResponseJson { get; set; }
        public DateTime InitiatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ConfirmedAt { get; set; }
    }

    public class SmsTemplate
    {
        public int TemplateId { get; set; }
        public string TemplateName { get; set; } = default!;
        public string ContentEn { get; set; } = default!;
        public string? ContentMr { get; set; }
        public string DLTTemplateId { get; set; } = default!;
    }

    public class SmsLog
    {
        public long SmsLogId { get; set; }
        public long? ReceiptId { get; set; }
        public Receipt? Receipt { get; set; }
        public string MobileNumber { get; set; } = default!;
        public int TemplateId { get; set; }
        public SmsTemplate Template { get; set; } = default!;
        public string Content { get; set; } = default!;
        public string Status { get; set; } = default!;
        public string? ProviderResponse { get; set; }
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }

    public class AuditLog
    {
        public long AuditLogId { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = default!;
        public string Action { get; set; } = default!;
        public string EntityType { get; set; } = default!;
        public string EntityId { get; set; } = default!;
        public string? BeforeJson { get; set; }
        public string? AfterJson { get; set; }
        public string? IPAddress { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class LoginHistory
    {
        public long LoginHistoryId { get; set; }
        public int? UserId { get; set; }
        public string MobileNumber { get; set; } = default!;
        public bool Success { get; set; }
        public string? IPAddress { get; set; }
        public string? DeviceInfo { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class RefreshToken
    {
        public long RefreshTokenId { get; set; }
        public string Token { get; set; } = default!;
        public int UserId { get; set; }
        public User User { get; set; } = default!;
        public bool IsRevoked { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class OtpRequest
    {
        public long OtpId { get; set; }
        public string MobileNumber { get; set; } = default!;
        public string OtpHash { get; set; } = default!;
        public DateTime ExpiresAt { get; set; }
        public int Attempts { get; set; }
        public DateTime? ConsumedAt { get; set; }
    }

    public class OtaMaster
    {
        public int OtaMasterId { get; set; }
        public int MarketId { get; set; }
        public string OtaNo { get; set; } = default!;
        public bool IsActive { get; set; } = true;
    }

    public class GaleMaster
    {
        public int GaleMasterId { get; set; }
        public int MarketId { get; set; }
        public string GaleNo { get; set; } = default!;
        public bool IsActive { get; set; } = true;
    }

    // System-owned counter, never app-side max()+1, avoids race conditions at a busy counter.
    public class ReceiptSequence
    {
        public int Id { get; set; }
        public int MarketId { get; set; }
        public string FinancialYear { get; set; } = default!;
        public int LastNumber { get; set; }
    }
}
