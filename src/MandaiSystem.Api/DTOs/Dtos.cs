namespace MandaiSystem.Api.DTOs
{
    public record LoginPasswordRequest(string MobileNumber, string Password);
    public record OtpRequestDto(string MobileNumber);
    public record OtpVerifyDto(string MobileNumber, string Otp);
    public record RefreshRequest(string RefreshToken);
    public record UserUpsertRequest(string FullName, string MobileNumber, int RoleId, bool IsActive, string? Email = null);
    public record UserMarketAssignmentsRequest(int[] MarketIds);
    public record ReceiptTypeUpsertRequest(string TypeName, bool IsActive);
    /// <summary>Fixed tax and base amounts for a Pheri Parvana receipt type.</summary>
    public sealed record SetFixedReceiptAmountsRequest(decimal FixedBaseAmount, decimal FixedSGSTAmount, decimal FixedCGSTAmount);
    public record FeriParvanaUpsertRequest(
        string ApplicantFullName,
        string ApplicantMobileNumber,
        int MarketId,
        string ApplicantAddress,
        string BusinessType,
        DateTime DateFrom);
    public record PropertyMasterUpsertRequest(
        string CustomerFullName,
        string CustomerMobileNumber,
        string? CustomerEmail,
        int MarketId,
        string OtaGaleNo,
        decimal? UnitSevakar,
        int? BusinessTypeId,
        int? EducationTypeId,
        bool IsHigherEducation,
        DateTime? ClosedAt);

    public record CustomerInput(string MobileNumber, string FullName, string? Email);
    public record PropertyInput(string? OtaGaleNo);
    public record ReceiptDetailInput(int AccountHeadId, string Particulars, decimal Amount);
    public record FeriParvanaDetailInput(string Particulars, decimal Amount);
    public record FeriParvanaInput(string ApplicantAddress, string BusinessType, DateTime DateFrom, List<FeriParvanaDetailInput> Details);

    public record CreateReceiptRequest(
        int MarketId,
        int ReceiptTypeId,
        CustomerInput Customer,
        PropertyInput Property,
        decimal BaseAmount,
        string? BaseAmountOverrideReason,
        string PaymentMode // Cash | UPI | Card | Bank
        , FeriParvanaInput? FeriParvana = null
    );

    public record VoidReceiptRequest(string Reason);

    public record ReceiptResponse(
        long ReceiptId,
        string ReceiptNumber,
        string Status,
        decimal BaseAmount,
        decimal CGSTAmount,
        decimal SGSTAmount,
        decimal ParvanaFeeAmount,
        decimal TotalAmount,
        string AmountInWords,
        string? PaymentUrl
    );

    public record DashboardSummary(
        decimal TodaysCollection,
        decimal MonthlyCollection,
        decimal CashCollection,
        decimal OnlineCollection,
        int TotalReceipts,
        int PendingPayments,
        List<EmployeeCollection> EmployeeWise,
        List<MarketCollection> MarketWise,
        List<RecentTransaction> RecentTransactions
    );
    public record EmployeeCollection(string EmployeeName, decimal Total);
    public record MarketCollection(string MarketName, decimal Total);
    public record RecentTransaction(string ReceiptNumber, string CustomerName, string MarketName, decimal Amount, string PaymentMode, string Status, DateTime IssueDate);

    public record MasterCrudResult(bool Success, string Message);
}
