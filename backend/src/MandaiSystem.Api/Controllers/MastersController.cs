using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MandaiSystem.Api.DTOs;
using MandaiSystem.Domain.Entities;
using MandaiSystem.Infrastructure.Data;
using MandaiSystem.Api.Helpers;

namespace MandaiSystem.Api.Controllers
{
    // Generic pattern repeated per master entity so every list is driven
    // entirely by the database - creating/editing here is the ONLY way
    // rows exist; nothing is pre-populated with fabricated values.

    [ApiController]
    [Route("api/v1/masters/markets")]
    [Authorize]
    public class MarketsController : ControllerBase
    {
        readonly AppDbContext _db;
        public MarketsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] bool includeInactive = true, [FromQuery] bool forFeriParvana = false, CancellationToken ct = default)
        {
            var q = _db.Markets.AsQueryable();
            var allowedMarkets = User.IsMarketAdmin() ? null : User.GetAllowedMarketIds();
            if (forFeriParvana) q = q.Where(m => m.IsActive);
            else if (allowedMarkets != null) q = q.Where(m => allowedMarkets.Contains(m.MarketId));
            if (!includeInactive) q = q.Where(m => m.IsActive);
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(m => m.MarketName.Contains(search) || m.MarketCode.Contains(search) || (m.Ward ?? string.Empty).Contains(search));
            return Ok(await q.OrderBy(m => m.MarketName).ToListAsync(ct));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(Market market, CancellationToken ct)
        {
            _db.Markets.Add(market);
            await _db.SaveChangesAsync(ct);
            return Ok(market);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Update(int id, Market input, CancellationToken ct)
        {
            var m = await _db.Markets.FindAsync(new object[] { id }, ct);
            if (m == null) return NotFound();
            m.MarketName = input.MarketName; m.MarketNameMr = input.MarketNameMr;
            m.MarketCode = input.MarketCode;
            m.Address = input.Address; m.Ward = input.Ward; m.IsActive = input.IsActive;
            await _db.SaveChangesAsync(ct);
            return Ok(m);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var market = await _db.Markets.FindAsync(new object[] { id }, ct);
            if (market == null) return NotFound();
            var before = new { market.MarketId, market.MarketCode, market.MarketName, market.Address, market.Ward, market.IsActive };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Delete", "Market", market.MarketId.ToString(), before, null));
            _db.Markets.Remove(market);
            try
            {
                await _db.SaveChangesAsync(ct);
                return NoContent();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { error = new { code = "MARKET_IN_USE", message = "This market is referenced by existing records and cannot be deleted." } });
            }
        }
    }

    [ApiController]
    [Route("api/v1/masters/feri-parvana")]
    [Authorize]
    public class FeriParvanaMastersController : ControllerBase
    {
        readonly AppDbContext _db;
        public FeriParvanaMastersController(AppDbContext db) => _db = db;

        static string NormalizeMobile(string value)
        {
            var digits = new string((value ?? string.Empty).Where(char.IsDigit).ToArray());
            return digits.Length == 12 && digits.StartsWith("91") ? digits[2..] : digits;
        }

        [HttpGet("departments")]
        public async Task<IActionResult> Departments(CancellationToken ct) => Ok(await _db.Departments.Where(x => x.IsActive).OrderBy(x => x.DepartmentName).ToListAsync(ct));

        [HttpGet("account-heads")]
        public async Task<IActionResult> AccountHeads(CancellationToken ct) => Ok(await _db.AccountHeads.Where(x => x.IsActive).OrderBy(x => x.AccountHeadName).ToListAsync(ct));

        [HttpGet("permits")]
        public async Task<IActionResult> Permits(int marketId, string? applicantMobile, CancellationToken ct)
        {
            if (!User.HasMarketAccess(marketId)) return Forbid();
            var q = _db.FeriParvanaPermits.Include(x => x.Customer).Where(x => x.MarketId == marketId && x.Status == "Active" && x.DateTo >= IndiaToday());
            if (!string.IsNullOrWhiteSpace(applicantMobile)) q = q.Where(x => x.Customer.MobileNumber == applicantMobile);
            return Ok(await q.OrderBy(x => x.DateFrom).ToListAsync(ct));
        }

        [HttpGet("records")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Records(string? search, string? status, int? marketId, CancellationToken ct)
        {
            var q = _db.FeriParvanaPermits.Include(x => x.Customer).Include(x => x.Market).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
                q = q.Where(x => x.Customer.FullName.Contains(search) || x.Customer.MobileNumber.Contains(search) || x.BusinessType.Contains(search));
            if (!string.IsNullOrWhiteSpace(status)) q = q.Where(x => x.Status == status);
            if (marketId.HasValue) q = q.Where(x => x.MarketId == marketId.Value);
            return Ok(await q.OrderByDescending(x => x.DateFrom).Select(x => new
            {
                x.PermitId, x.Customer, x.MarketId, x.Market, x.BusinessType, x.DateFrom, x.DateTo,
                ReceiptNumber = _db.Receipts.Where(r => r.FeriParvanaPermitId == x.PermitId).OrderByDescending(r => r.CreatedAt).Select(r => r.ReceiptNumber).FirstOrDefault()
            }).ToListAsync(ct));
        }

        [HttpPost("records")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> CreateRecord(FeriParvanaUpsertRequest input, CancellationToken ct)
        {
            var validation = await ValidateRecord(input, null, ct);
            if (validation != null) return validation;
            var customer = await FindOrCreateCustomer(input, ct);
            var permit = new FeriParvanaPermit
            {
                CustomerId = customer.CustomerId, MarketId = input.MarketId,
                BusinessType = input.BusinessType.Trim(), DateFrom = input.DateFrom.Date, DateTo = input.DateFrom.Date.AddYears(1)
            };
            _db.FeriParvanaPermits.Add(permit);
            await _db.SaveChangesAsync(ct);
            return Ok(permit);
        }

        [HttpPut("records/{id:long}")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> UpdateRecord(long id, FeriParvanaUpsertRequest input, CancellationToken ct)
        {
            var permit = await _db.FeriParvanaPermits.FirstOrDefaultAsync(x => x.PermitId == id, ct);
            if (permit == null) return NotFound();
            var validation = await ValidateRecord(input, id, ct);
            if (validation != null) return validation;
            var customer = await FindOrCreateCustomer(input, ct);
            permit.CustomerId = customer.CustomerId; permit.MarketId = input.MarketId;
            permit.BusinessType = input.BusinessType.Trim(); permit.DateFrom = input.DateFrom.Date; permit.DateTo = input.DateFrom.Date.AddYears(1);
            await _db.SaveChangesAsync(ct);
            return Ok(permit);
        }

        [HttpDelete("records/{id:long}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteRecord(long id, CancellationToken ct)
        {
            var permit = await _db.FeriParvanaPermits.Include(x => x.Customer).Include(x => x.Market)
                .FirstOrDefaultAsync(x => x.PermitId == id, ct);
            if (permit == null) return NotFound();
            var receiptNumber = await _db.Receipts.IgnoreQueryFilters()
                .Where(r => r.FeriParvanaPermitId == permit.PermitId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => r.ReceiptNumber)
                .FirstOrDefaultAsync(ct);
            var before = new
            {
                permit.PermitId,
                permit.CustomerId,
                ApplicantName = permit.Customer.FullName,
                ApplicantMobile = permit.Customer.MobileNumber,
                permit.MarketId,
                MarketName = permit.Market.MarketName,
                permit.BusinessType,
                permit.DateFrom,
                permit.DateTo,
                permit.Status,
                ReceiptNumber = receiptNumber
            };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Delete", "FeriParvanaPermit", permit.PermitId.ToString(), before, null));
            _db.FeriParvanaPermits.Remove(permit);
            try { await _db.SaveChangesAsync(ct); return NoContent(); }
            catch (DbUpdateException) { return BadRequest(new { error = new { code = "PERMIT_IN_USE", message = "This permit is referenced by a receipt and cannot be deleted." } }); }
        }

        async Task<Customer> FindOrCreateCustomer(FeriParvanaUpsertRequest input, CancellationToken ct)
        {
            var mobile = NormalizeMobile(input.ApplicantMobileNumber);
            var customer = await _db.Customers.FirstOrDefaultAsync(x => x.MobileNumber == mobile, ct);
            if (customer == null)
            {
                customer = new Customer { FullName = input.ApplicantFullName.Trim(), MobileNumber = mobile };
                _db.Customers.Add(customer);
            }
            else { customer.FullName = input.ApplicantFullName.Trim(); }
            await _db.SaveChangesAsync(ct);
            return customer;
        }

        async Task<IActionResult?> ValidateRecord(FeriParvanaUpsertRequest input, long? id, CancellationToken ct)
        {
            var mobile = NormalizeMobile(input.ApplicantMobileNumber);
            if (mobile.Length != 10) return BadRequest(new { error = new { code = "INVALID_MOBILE", message = "Applicant mobile number must be 10 digits." } });
            if (string.IsNullOrWhiteSpace(input.ApplicantFullName) || string.IsNullOrWhiteSpace(input.ApplicantAddress) || string.IsNullOrWhiteSpace(input.BusinessType)) return BadRequest(new { error = new { code = "REQUIRED_FIELD", message = "Customer Name, address, and business type are required." } });
            if (input.DateFrom.Date < IndiaToday()) return BadRequest(new { error = new { code = "INVALID_DATE_FROM", message = "Date From cannot be earlier than the current date." } });
            if (!await _db.Markets.AnyAsync(x => x.MarketId == input.MarketId && x.IsActive, ct)) return BadRequest(new { error = new { code = "INVALID_MARKET", message = "Market is not active." } });
            return null;
        }

        static DateTime IndiaToday()
        {
            TimeZoneInfo zone;
            try { zone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time"); }
            catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"); }
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        }
    }

    [ApiController]
    [Route("api/v1/masters/receipt-types")]
    [Authorize]
    public class ReceiptTypesController : ControllerBase
    {
        readonly AppDbContext _db;
        public ReceiptTypesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] bool includeInactive = false, CancellationToken ct = default)
        {
            var q = _db.ReceiptTypes.AsQueryable();
            if (!includeInactive) q = q.Where(x => x.IsActive);
            if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => x.TypeName.Contains(search));
            return Ok(await q.OrderBy(x => x.TypeName).ToListAsync(ct));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(ReceiptTypeUpsertRequest input, CancellationToken ct)
        {
            var receiptType = new ReceiptType { TypeName = input.TypeName, IsActive = input.IsActive };
            _db.ReceiptTypes.Add(receiptType);
            await _db.SaveChangesAsync(ct);
            return Ok(receiptType);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Update(int id, ReceiptTypeUpsertRequest input, CancellationToken ct)
        {
            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { id }, ct);
            if (receiptType == null) return NotFound();
            receiptType.TypeName = input.TypeName;
            receiptType.IsActive = input.IsActive;
            await _db.SaveChangesAsync(ct);
            return Ok(receiptType);
        }

        [HttpPut("{id:int}/fixed-amounts")]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> SetFixedAmounts(int id, SetFixedReceiptAmountsRequest input, CancellationToken ct)
        {
            if (input.FixedBaseAmount <= 0 || input.FixedSGSTAmount < 0 || input.FixedCGSTAmount < 0)
                return BadRequest(new { error = new { code = "INVALID_FIXED_AMOUNTS", message = "Base amount must be positive and tax amounts cannot be negative." } });

            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { id }, ct);
            if (receiptType == null) return NotFound();
            if (!new[] { "Receipt", "Pheri Parvana", "Feri Parvana" }.Contains(receiptType.TypeName.Trim(), StringComparer.OrdinalIgnoreCase))
                return BadRequest(new { error = new { code = "INVALID_RECEIPT_TYPE", message = "Fixed Pheri Parvana amounts can only be set for Pheri Parvana receipt types." } });

            var accountHead = await _db.AccountHeads.FirstOrDefaultAsync(a => a.AccountHeadName == "फेरी परवाना शुल्क" && a.IsActive, ct);
            if (accountHead == null)
                return BadRequest(new { error = new { code = "INVALID_ACCOUNT_HEAD", message = "The active Pheri Parvana account head is missing. Apply the pending database migration first." } });

            var before = new
            {
                receiptType.FixedBaseAmount,
                receiptType.FixedSGSTAmount,
                receiptType.FixedCGSTAmount,
                receiptType.FixedAccountHeadId
            };
            receiptType.FixedBaseAmount = input.FixedBaseAmount;
            receiptType.FixedSGSTAmount = input.FixedSGSTAmount;
            receiptType.FixedCGSTAmount = input.FixedCGSTAmount;
            receiptType.FixedAccountHeadId = accountHead.AccountHeadId;
            var after = new
            {
                receiptType.FixedBaseAmount,
                receiptType.FixedSGSTAmount,
                receiptType.FixedCGSTAmount,
                receiptType.FixedAccountHeadId
            };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Update", "ReceiptType", receiptType.ReceiptTypeId.ToString(), before, after));
            await _db.SaveChangesAsync(ct);
            return Ok(new { receiptType.ReceiptTypeId, receiptType.TypeName, receiptType.FixedBaseAmount, receiptType.FixedSGSTAmount, receiptType.FixedCGSTAmount, receiptType.FixedAccountHeadId });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var receiptType = await _db.ReceiptTypes.FindAsync(new object[] { id }, ct);
            if (receiptType == null) return NotFound();
            var before = new { receiptType.ReceiptTypeId, receiptType.TypeName, receiptType.IsActive };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Delete", "ReceiptType", receiptType.ReceiptTypeId.ToString(), before, null));
            _db.ReceiptTypes.Remove(receiptType);
            try
            {
                await _db.SaveChangesAsync(ct);
                return NoContent();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { error = new { code = "RECEIPT_TYPE_IN_USE", message = "This receipt type is referenced by existing records and cannot be deleted." } });
            }
        }
    }

    [ApiController]
    [Route("api/v1/masters/business-types")]
    [Authorize]
    public class BusinessTypesController : ControllerBase
    {
        readonly AppDbContext _db;
        public BusinessTypesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct) => Ok(await _db.BusinessTypes.Where(x => x.IsActive).ToListAsync(ct));

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(BusinessType input, CancellationToken ct)
        {
            _db.BusinessTypes.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }
    }

    [ApiController]
    [Route("api/v1/masters/education-types")]
    [Authorize]
    public class EducationTypesController : ControllerBase
    {
        readonly AppDbContext _db;
        public EducationTypesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct) => Ok(await _db.EducationTypes.Where(x => x.IsActive).ToListAsync(ct));

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(EducationType input, CancellationToken ct)
        {
            _db.EducationTypes.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }
    }

    [ApiController]
    [Route("api/v1/masters/gst-configuration")]
    [Authorize]
    public class GstConfigurationController : ControllerBase
    {
        readonly AppDbContext _db;
        public GstConfigurationController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(int? marketId, CancellationToken ct)
        {
            var q = _db.GSTConfigurations.AsQueryable();
            if (marketId.HasValue) q = q.Where(x => x.MarketId == marketId);
            return Ok(await q.OrderByDescending(x => x.EffectiveFrom).ToListAsync(ct));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Create(GSTConfiguration input, CancellationToken ct)
        {
            _db.GSTConfigurations.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }
    }

    [ApiController]
    [Route("api/v1/masters/rate-card")]
    [Authorize]
    public class RateCardController : ControllerBase
    {
        readonly AppDbContext _db;
        public RateCardController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(int? marketId, CancellationToken ct)
        {
            var q = _db.RateCards.AsQueryable();
            if (marketId.HasValue) q = q.Where(x => x.MarketId == marketId);
            return Ok(await q.OrderByDescending(x => x.EffectiveFrom).ToListAsync(ct));
        }

        [HttpPost]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(RateCard input, CancellationToken ct)
        {
            _db.RateCards.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }
    }

    [ApiController]
    [Route("api/v1/masters/sms-templates")]
    [Authorize]
    public class SmsTemplatesController : ControllerBase
    {
        readonly AppDbContext _db;
        public SmsTemplatesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List(CancellationToken ct) => Ok(await _db.SmsTemplates.ToListAsync(ct));

        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Create(SmsTemplate input, CancellationToken ct)
        {
            _db.SmsTemplates.Add(input);
            await _db.SaveChangesAsync(ct);
            return Ok(input);
        }
    }

    [ApiController]
    [Route("api/v1/masters/employees")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public class EmployeesController : ControllerBase
    {
        const string AdminMobileNumber = "9588629955";

        readonly AppDbContext _db;
        public EmployeesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct) =>
            Ok(await _db.Users.Include(u => u.Role)
                .Where(u => string.IsNullOrWhiteSpace(search)
                    || u.FullName.Contains(search)
                    || u.MobileNumber.Contains(search)
                    || u.Role.RoleName.Contains(search))
                .OrderBy(u => u.FullName)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName,
                    u.MobileNumber,
                    u.Email,
                    u.RoleId,
                    RoleName = u.Role.RoleName,
                    u.IsActive,
                    MarketIds = u.MarketAssignments
                        .Where(a => a.AssignedTo == null)
                        .Select(a => a.MarketId)
                        .ToList()
                })
                .ToListAsync(ct));

        [HttpGet("/api/v1/masters/user-roles")]
        public async Task<IActionResult> ListRoles(CancellationToken ct) =>
            Ok(await _db.Roles
                .Where(r => r.RoleName == "Employee" || r.RoleName == "Market Officer" || r.RoleName == "Auditor")
                .OrderBy(r => r.RoleName)
                .Select(r => new { r.RoleId, r.RoleName })
                .ToListAsync(ct));

        [HttpPost]
        public async Task<IActionResult> Create(UserUpsertRequest input, CancellationToken ct)
        {
            var normalizedMobile = new string((input.MobileNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (normalizedMobile.Length == 12 && normalizedMobile.StartsWith("91")) normalizedMobile = normalizedMobile[2..];
            if (normalizedMobile.Length != 10) return BadRequest(new { error = new { code = "INVALID_MOBILE", message = "Mobile number must be 10 digits." } });
            if (normalizedMobile == AdminMobileNumber) return BadRequest(new { error = new { code = "ADMIN_MOBILE_RESERVED", message = "This mobile number is reserved for the system admin." } });

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == input.RoleId && (r.RoleName == "Employee" || r.RoleName == "Market Officer" || r.RoleName == "Auditor"), ct);
            if (role == null) return BadRequest(new { error = new { code = "INVALID_ROLE", message = "Only employee, Market Officer, or Auditor roles can be assigned here." } });

            var user = new User
            {
                FullName = input.FullName,
                MobileNumber = normalizedMobile,
                RoleId = role.RoleId,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N")),
                IsActive = input.IsActive,
                Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim()
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
            return Ok(new { user.UserId, user.FullName, user.MobileNumber, user.Email, user.RoleId, RoleName = role.RoleName, user.IsActive });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UserUpsertRequest input, CancellationToken ct)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id, ct);
            if (user == null) return NotFound();

            var normalizedMobile = new string((input.MobileNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (normalizedMobile.Length == 12 && normalizedMobile.StartsWith("91")) normalizedMobile = normalizedMobile[2..];
            if (normalizedMobile.Length != 10) return BadRequest(new { error = new { code = "INVALID_MOBILE", message = "Mobile number must be 10 digits." } });

            if (user.MobileNumber == AdminMobileNumber || normalizedMobile == AdminMobileNumber)
            {
                user.MobileNumber = AdminMobileNumber;
                user.FullName = string.IsNullOrWhiteSpace(input.FullName) ? "System Admin" : input.FullName;
                user.IsActive = true;
                var adminRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleName == "SuperAdmin", ct);
                if (adminRole == null) return BadRequest(new { error = new { code = "ADMIN_ROLE_MISSING", message = "SuperAdmin role not found." } });
                user.RoleId = adminRole.RoleId;
            }
            else
            {
                var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == input.RoleId && (r.RoleName == "Employee" || r.RoleName == "Market Officer" || r.RoleName == "Auditor"), ct);
                if (role == null) return BadRequest(new { error = new { code = "INVALID_ROLE", message = "Only employee, Market Officer, or Auditor roles can be assigned here." } });

                user.FullName = input.FullName;
                user.MobileNumber = normalizedMobile;
                user.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
                user.RoleId = role.RoleId;
                user.IsActive = input.IsActive;
            }

            await _db.SaveChangesAsync(ct);
            return Ok(await _db.Users.Include(u => u.Role)
                .Where(u => u.UserId == user.UserId)
                .Select(u => new { u.UserId, u.FullName, u.MobileNumber, u.Email, u.RoleId, RoleName = u.Role.RoleName, u.IsActive })
                .FirstAsync(ct));
        }

        [HttpPut("{id:int}/market-assignments")]
        public async Task<IActionResult> SetMarketAssignments(int id, UserMarketAssignmentsRequest input, CancellationToken ct)
        {
            var user = await _db.Users.FindAsync(new object[] { id }, ct);
            if (user == null) return NotFound();

            var marketIds = (input.MarketIds ?? Array.Empty<int>()).Distinct().ToArray();
            var activeMarketIds = await _db.Markets
                .Where(m => marketIds.Contains(m.MarketId) && m.IsActive)
                .Select(m => m.MarketId)
                .ToListAsync(ct);
            if (activeMarketIds.Count != marketIds.Length)
                return BadRequest(new { error = new { code = "INVALID_MARKET", message = "Every assigned market must exist and be active." } });

            var current = await _db.EmployeeMarketAssignments
                .Where(a => a.UserId == id && a.AssignedTo == null)
                .ToListAsync(ct);
            foreach (var assignment in current.Where(a => !activeMarketIds.Contains(a.MarketId)))
                assignment.AssignedTo = DateTime.UtcNow.Date;

            foreach (var marketId in activeMarketIds.Where(mid => current.All(a => a.MarketId != mid)))
                _db.EmployeeMarketAssignments.Add(new EmployeeMarketAssignment { UserId = id, MarketId = marketId });

            await _db.SaveChangesAsync(ct);
            return Ok(await _db.EmployeeMarketAssignments
                .Where(a => a.UserId == id && a.AssignedTo == null)
                .Select(a => a.MarketId)
                .ToListAsync(ct));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var user = await _db.Users.FindAsync(new object[] { id }, ct);
            if (user == null) return NotFound();
            if (user.MobileNumber == AdminMobileNumber)
                return BadRequest(new { error = new { code = "ADMIN_DELETE_FORBIDDEN", message = "The reserved admin account cannot be deleted." } });

            var before = new { user.UserId, user.FullName, user.MobileNumber, user.Email, user.RoleId, user.IsActive };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Delete", "User", user.UserId.ToString(), before, null));
            _db.Users.Remove(user);
            try
            {
                await _db.SaveChangesAsync(ct);
                return NoContent();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { error = new { code = "USER_IN_USE", message = "This user is referenced by existing records and cannot be deleted." } });
            }
        }
    }

    [ApiController]
    [Route("api/v1/masters/properties")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public class PropertyMastersController : ControllerBase
    {
        readonly AppDbContext _db;
        public PropertyMastersController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct)
        {
            var q = _db.PropertyDetails
                .Include(p => p.Customer)
                .Include(p => p.Market)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                q = q.Where(p =>
                    p.OtaGaleNo.Contains(search)
                    || p.Customer.FullName.Contains(search)
                    || p.Customer.MobileNumber.Contains(search)
                    || (p.Customer.Email ?? string.Empty).Contains(search)
                    || p.Market.MarketName.Contains(search)
                    || p.Market.MarketCode.Contains(search));
            }

            return Ok(await q.OrderBy(p => p.Market.MarketName).ThenBy(p => p.OtaGaleNo)
                .Select(p => new
                {
                    p.PropertyId,
                    p.CustomerId,
                    CustomerFullName = p.Customer.FullName,
                    CustomerMobileNumber = p.Customer.MobileNumber,
                    CustomerEmail = p.Customer.Email,
                    p.MarketId,
                    MarketName = p.Market.MarketName,
                    p.OtaGaleNo,
                    p.UnitSevakar,
                    p.BusinessTypeId,
                    p.EducationTypeId,
                    p.IsHigherEducation,
                    p.ClosedAt
                }).ToListAsync(ct));
        }

        [HttpPost]
        public async Task<IActionResult> Create(PropertyMasterUpsertRequest input, CancellationToken ct)
        {
            var customer = await UpsertCustomerAsync(input.CustomerMobileNumber, input.CustomerFullName, input.CustomerEmail, null, ct);
            var property = new PropertyDetail
            {
                CustomerId = customer.CustomerId,
                MarketId = input.MarketId,
                OtaGaleNo = input.OtaGaleNo.Trim(),
                UnitSevakar = input.UnitSevakar,
                BusinessTypeId = input.BusinessTypeId,
                EducationTypeId = input.EducationTypeId,
                IsHigherEducation = input.IsHigherEducation,
                ClosedAt = input.ClosedAt?.Date
            };
            _db.PropertyDetails.Add(property);
            await _db.SaveChangesAsync(ct);
            return Ok(property);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, PropertyMasterUpsertRequest input, CancellationToken ct)
        {
            var property = await _db.PropertyDetails.Include(p => p.Customer).FirstOrDefaultAsync(p => p.PropertyId == id, ct);
            if (property == null) return NotFound();

            var customer = await UpsertCustomerAsync(input.CustomerMobileNumber, input.CustomerFullName, input.CustomerEmail, property.CustomerId, ct);
            property.CustomerId = customer.CustomerId;
            property.MarketId = input.MarketId;
            property.OtaGaleNo = input.OtaGaleNo.Trim();
            property.UnitSevakar = input.UnitSevakar;
            property.BusinessTypeId = input.BusinessTypeId;
            property.EducationTypeId = input.EducationTypeId;
            property.IsHigherEducation = input.IsHigherEducation;
            property.ClosedAt = input.ClosedAt?.Date;

            await _db.SaveChangesAsync(ct);
            return Ok(property);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var property = await _db.PropertyDetails.FindAsync(new object[] { id }, ct);
            if (property == null) return NotFound();
            var before = new { property.PropertyId, property.CustomerId, property.MarketId, property.OtaGaleNo, property.UnitSevakar, property.ClosedAt };
            _db.AuditLogs.Add(AuditLogRecorder.Create(User, HttpContext, "Delete", "Property", property.PropertyId.ToString(), before, null));
            _db.PropertyDetails.Remove(property);
            try
            {
                await _db.SaveChangesAsync(ct);
                return NoContent();
            }
            catch (DbUpdateException)
            {
                return BadRequest(new { error = new { code = "PROPERTY_IN_USE", message = "This OTA/Gale record is referenced by existing receipts and cannot be deleted." } });
            }
        }

        async Task<Customer> UpsertCustomerAsync(string mobileNumber, string fullName, string? email, int? currentCustomerId, CancellationToken ct)
        {
            var normalizedMobile = new string((mobileNumber ?? string.Empty).Where(char.IsDigit).ToArray());
            if (normalizedMobile.Length == 12 && normalizedMobile.StartsWith("91")) normalizedMobile = normalizedMobile[2..];
            if (normalizedMobile.Length != 10)
                throw new InvalidOperationException("Customer mobile number must be 10 digits.");

            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.MobileNumber == normalizedMobile, ct);
            if (customer == null && currentCustomerId.HasValue)
                customer = await _db.Customers.FirstOrDefaultAsync(c => c.CustomerId == currentCustomerId.Value, ct);

            if (customer == null)
            {
                customer = new Customer
                {
                    MobileNumber = normalizedMobile,
                    FullName = fullName.Trim(),
                    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim()
                };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync(ct);
                return customer;
            }

            customer.MobileNumber = normalizedMobile;
            customer.FullName = fullName.Trim();
            customer.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            await _db.SaveChangesAsync(ct);
            return customer;
        }
    }
}
