using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.Script.Serialization;

namespace MandaiSystem
{
    public partial class NewReceipt : System.Web.UI.Page
    {
        [Serializable]
        private sealed class PendingRazorpayReceipt
        {
            public PendingRazorpayReceipt() { }

            public int UserId { get; set; }
            public int MarketId { get; set; }
            public int ReceiptTypeId { get; set; }
            public string TypeName { get; set; }
            public string CustomerMobile { get; set; }
            public string CustomerName { get; set; }
            public string PropertyNumber { get; set; }
            public decimal BaseAmount { get; set; }
            public string OverrideReason { get; set; }
            public decimal CGSTAmount { get; set; }
            public decimal SGSTAmount { get; set; }
            public decimal ParvanaFeeAmount { get; set; }
            public decimal TotalAmount { get; set; }
            public string ApplicantAddress { get; set; }
            public string BusinessType { get; set; }
            public DateTime? LicenseValidFrom { get; set; }
            public string Particulars { get; set; }
            public string OrderId { get; set; }
            public string OrderResponseJson { get; set; }
            public int PethId { get; set; }
            public int? ZoneId { get; set; }
        }

        [Serializable]
        private sealed class VerifiedRazorpayPayment
        {
            public string OrderId { get; set; }
            public string PaymentId { get; set; }
            public PendingRazorpayReceipt Receipt { get; set; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!IsPostBack)
            {
                txtEmployee.Text = Security.CurrentName();
                DateTime financialYearStart = GetFinancialYearStart(DateTime.Today);
                txtDateFrom.Text = financialYearStart.ToString("yyyy-MM-dd");
                txtDateTo.Text = GetFinancialYearEnd(financialYearStart).ToString("yyyy-MM-dd");
                txtBaseAmount.ReadOnly = !(Security.CurrentRole() == "SuperAdmin" || Security.CurrentRole() == "Admin");
                LoadMarkets();
                LoadTypes();
                LoadPeth();
                LoadZones();
            }
        }

        protected void txtDateFrom_TextChanged(object sender, EventArgs e)
        {
            DateTime fromDate;
            if (DateTime.TryParse(txtDateFrom.Text, out fromDate))
                txtDateTo.Text = GetFinancialYearEnd(fromDate).ToString("yyyy-MM-dd");
        }

        static DateTime GetFinancialYearStart(DateTime date)
        {
            return new DateTime(date.Month >= 4 ? date.Year : date.Year - 1, 4, 1);
        }

        static DateTime GetFinancialYearEnd(DateTime date)
        {
            return new DateTime(date.Month >= 4 ? date.Year + 1 : date.Year, 3, 31);
        }

        void LoadMarkets()
        {
            var role = Security.CurrentRole();
            var sql = "SELECT MarketId,MarketName FROM Markets WHERE IsActive=1";
            var parameters = new SqlParameter[] { };
            if (role == "Market Officer")
            {
                sql += @" AND MarketId IN (SELECT MarketId FROM EmployeeMarketAssignment
                          WHERE UserId=@UserId AND IsActive=1 AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
                parameters = new[] { new SqlParameter("@UserId", Security.CurrentUserId()) };
            }
            sql += " ORDER BY MarketName";
            ddlMarket.DataSource = Database.Table(sql, parameters);
            ddlMarket.DataTextField = "MarketName";
            ddlMarket.DataValueField = "MarketId";
            ddlMarket.DataBind();
            ddlMarket.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select market...", ""));
        }

        void LoadTypes()
        {
            string query = Security.IsPheriParvanaAuthorized()
                ? @"SELECT ReceiptTypeId,
                           CASE WHEN LOWER(LTRIM(RTRIM(TypeName))) IN ('receipt','pheri parvana','feri parvana')
                                THEN 'Pheri Parvana' ELSE TypeName END AS TypeName
                    FROM ReceiptTypes
                    WHERE IsActive=1
                      AND (LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale')
                           OR ReceiptTypeId=(
                               SELECT TOP 1 ReceiptTypeId FROM ReceiptTypes
                               WHERE IsActive=1
                                 AND LOWER(LTRIM(RTRIM(TypeName))) IN ('receipt','pheri parvana','feri parvana')
                               ORDER BY CASE LOWER(LTRIM(RTRIM(TypeName)))
                                   WHEN 'pheri parvana' THEN 0 WHEN 'feri parvana' THEN 1 ELSE 2 END))
                    ORDER BY CASE WHEN LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale') THEN 0 ELSE 1 END,TypeName"
                : @"SELECT ReceiptTypeId,TypeName FROM ReceiptTypes
                    WHERE IsActive=1 AND LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale')
                    ORDER BY TypeName";
            ddlType.DataSource = Database.Table(query);
            ddlType.DataTextField = "TypeName";
            ddlType.DataValueField = "ReceiptTypeId";
            ddlType.DataBind();
            ddlType.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select type...", ""));
        }

        void LoadPeth()
        {
            ddlPeth.DataSource = Database.Table(
                @"SELECT PethId,ExternalPethId,
                         PethNameMr + N' (' + PethNameEn + N')' AS DisplayName
                  FROM dbo.PethMaster WHERE IsActive=1 ORDER BY ExternalPethId");
            ddlPeth.DataTextField = "DisplayName";
            ddlPeth.DataValueField = "PethId";
            ddlPeth.DataBind();
            ddlPeth.Items.Insert(0,
                new System.Web.UI.WebControls.ListItem("Select Peth...", ""));
        }

        void LoadZones()
        {
            ddlZone.DataSource = Database.Table(
                "SELECT ZoneId,ZoneName FROM dbo.ZoneMaster WHERE IsActive=1 ORDER BY ZoneName");
            ddlZone.DataTextField = "ZoneName";
            ddlZone.DataValueField = "ZoneId";
            ddlZone.DataBind();
            ddlZone.Items.Insert(0,
                new System.Web.UI.WebControls.ListItem("No Zone", ""));
        }

        protected void ddlMarket_SelectedIndexChanged(object sender, EventArgs e) { SuggestAmount(); }
        protected void ddlType_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlFeri.Visible = false;
            pnlProperty.Visible = true;
            pnlCustomerLookup.Visible = false;
            ltPropertyLabel.Text = "OTA/Gale No.";
            if (string.IsNullOrEmpty(ddlType.SelectedValue)) { SuggestAmount(); return; }
            var typeName = Convert.ToString(Database.Scalar(
                "SELECT TypeName FROM ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", ddlType.SelectedValue)));
            if (!Security.CanAccessReceiptType(typeName))
            {
                ddlType.ClearSelection();
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                ltBreakdown.Text = "";
                return;
            }
            var key = (typeName ?? "").Trim().ToLowerInvariant();
            pnlFeri.Visible = Security.IsPheriParvanaType(key);
            pnlProperty.Visible = !pnlFeri.Visible;
            if (key == "ota")
            {
                ltPropertyLabel.Text = "OTA No.";
                ltCustomerLookupLabel.Text = "Ota Number (Gala_Ote_Number)";
                pnlCustomerLookup.Visible = true;
            }
            if (key == "gale")
            {
                ltPropertyLabel.Text = "GALE No. (enter the existing source value)";
                ltCustomerLookupLabel.Text = "PTN Number";
                pnlCustomerLookup.Visible = true;
            }
            if (pnlFeri.Visible)
                pnlCustomerLookup.Visible = false;
            SuggestAmount();
        }

        void SuggestAmount()
        {
            txtBaseAmount.Text = "";
            ltBreakdown.Text = "";
            if (string.IsNullOrEmpty(ddlMarket.SelectedValue) || string.IsNullOrEmpty(ddlType.SelectedValue)) return;
            int marketId = Convert.ToInt32(ddlMarket.SelectedValue);
            int typeId = Convert.ToInt32(ddlType.SelectedValue);
            DataTable typeTable = Database.Table(
                "SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId));
            if (typeTable.Rows.Count == 0) return;
            var row = typeTable.Rows[0];
            string typeName = Convert.ToString(row["TypeName"]);
            string key = typeName.Trim().ToLowerInvariant();
            if (!Security.CanAccessReceiptType(typeName))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            if (Security.IsPheriParvanaType(key))
            {
                if (row["FixedBaseAmount"] != DBNull.Value)
                {
                    txtBaseAmount.Text = Convert.ToDecimal(row["FixedBaseAmount"]).ToString("0.00");
                }
                else txtBaseAmount.Text = "4100.00";
                UpdateBreakdownPreview();
                return;
            }
            if (row["FixedBaseAmount"] != DBNull.Value)
            {
                txtBaseAmount.Text = Convert.ToDecimal(row["FixedBaseAmount"]).ToString("0.00");
            }
            else
            {
                object suggested = Database.Scalar(
                    @"SELECT TOP 1 Rate FROM RateCard
                      WHERE MarketId=@MarketId AND ReceiptTypeId=@TypeId
                        AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY EffectiveFrom DESC",
                    new SqlParameter("@MarketId", marketId),
                    new SqlParameter("@TypeId", typeId));
                if (suggested != null) txtBaseAmount.Text = Convert.ToDecimal(suggested).ToString("0.00");
            }
            UpdateBreakdownPreview();
        }

        void UpdateBreakdownPreview()
        {
            decimal baseAmount;
            if (!decimal.TryParse(txtBaseAmount.Text, out baseAmount) || baseAmount <= 0)
                baseAmount = 0m;
            int marketId = Convert.ToInt32(ddlMarket.SelectedValue);
            int typeId = Convert.ToInt32(ddlType.SelectedValue);
            DataTable typeTable = Database.Table(
                "SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId));
            if (typeTable.Rows.Count == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select an active receipt type.";
                return;
            }
            var row = typeTable.Rows[0];
            string key = Convert.ToString(row["TypeName"]).Trim().ToLowerInvariant();
            if (!Security.CanAccessReceiptType(Convert.ToString(row["TypeName"])))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            decimal cgst, sgst, parvana;
            decimal cgstRate = 0m, sgstRate = 0m, fixedCgst = 0m, fixedSgst = 0m;
            string calculationMode = "percent";
            if (key == "ota" || key == "gale")
            {
                cgstRate = 9m;
                sgstRate = 9m;
                cgst = Math.Round(baseAmount * cgstRate / 100m, 2);
                sgst = cgst;
                object configuredFee = Database.Scalar(
                    "SELECT ParvanaFeeAmount FROM OtaGaleParvanaConfiguration WHERE ConfigurationId=1");
                if (configuredFee == null || configuredFee == DBNull.Value)
                    throw new InvalidOperationException("The OTA/Gale Parvana fee has not been configured.");
                parvana = Convert.ToDecimal(configuredFee);
            }
            else if (key == "receipt" || key == "pheri parvana" || key == "feri parvana")
            {
                calculationMode = "fixed";
                if (row["FixedCGSTAmount"] != DBNull.Value && row["FixedSGSTAmount"] != DBNull.Value)
                {
                    cgst = Convert.ToDecimal(row["FixedCGSTAmount"]);
                    sgst = Convert.ToDecimal(row["FixedSGSTAmount"]);
                }
                else { cgst = 450m; sgst = 450m; }
                fixedCgst = cgst;
                fixedSgst = sgst;
                parvana = 0m;
            }
            else
            {
                var gst = Database.Table(
                    @"SELECT TOP 1 CGSTPercent,SGSTPercent,ParvanaFeeAmount FROM GSTConfiguration
                      WHERE (MarketId=@MarketId OR MarketId IS NULL)
                        AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY MarketId DESC,EffectiveFrom DESC",
                    new SqlParameter("@MarketId", marketId)).Rows;
                if (gst.Count == 0) { lblMessage.Text = "No active GST configuration found."; return; }
                cgstRate = Convert.ToDecimal(gst[0]["CGSTPercent"]);
                sgstRate = Convert.ToDecimal(gst[0]["SGSTPercent"]);
                cgst = Math.Round(baseAmount * cgstRate / 100m, 2);
                sgst = Math.Round(baseAmount * sgstRate / 100m, 2);
                parvana = Convert.ToDecimal(gst[0]["ParvanaFeeAmount"]);
            }
            var total = baseAmount + cgst + sgst + parvana;
            ltBreakdown.Text = string.Format(CultureInfo.InvariantCulture,
                "<span class=\"receipt-amount-operator\" aria-hidden=\"true\">+</span>" +
                "<div class=\"field receipt-amount-field\" data-calculation-mode=\"{0}\" data-cgst-rate=\"{1:0.####}\" data-sgst-rate=\"{2:0.####}\" data-fixed-cgst=\"{3:0.00}\" data-fixed-sgst=\"{4:0.00}\" data-fee=\"{5:0.00}\">" +
                "<label>CGST</label><output class=\"receipt-amount-value\">&#8377;<span data-breakdown-value=\"cgst\" aria-live=\"polite\">{6:N2}</span></output></div>" +
                "<span class=\"receipt-amount-operator\" aria-hidden=\"true\">+</span>" +
                "<div class=\"field receipt-amount-field\"><label>SGST</label><output class=\"receipt-amount-value\">&#8377;<span data-breakdown-value=\"sgst\" aria-live=\"polite\">{7:N2}</span></output></div>" +
                "<span class=\"receipt-amount-operator\" aria-hidden=\"true\">+</span>" +
                "<div class=\"field receipt-amount-field\"><label>Fee</label><output class=\"receipt-amount-value\">&#8377;<span data-breakdown-value=\"fee\" aria-live=\"polite\">{8:N2}</span></output></div>" +
                "<span class=\"receipt-amount-operator\" aria-hidden=\"true\">=</span>" +
                "<div class=\"field receipt-amount-field receipt-amount-total\"><label>Total</label><output class=\"receipt-amount-value\">&#8377;<span data-breakdown-value=\"total\" aria-live=\"polite\">{9:N2}</span></output></div>",
                calculationMode, cgstRate, sgstRate, fixedCgst, fixedSgst, parvana, cgst, sgst, parvana, total);
        }

        protected void btnCustomerLookup_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            gvCustomerLookup.DataSource = null;
            gvCustomerLookup.DataBind();
            string search = (txtCustomerLookup.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(search))
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "Enter the PTN or Ota identification number.";
                return;
            }

            int typeId;
            if (!int.TryParse(ddlType.SelectedValue, out typeId))
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "Select Gale or Ota before searching the customer master.";
                return;
            }

            string typeName = Convert.ToString(Database.Scalar(
                "SELECT TypeName FROM dbo.ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId)));
            if (!Security.CanAccessReceiptType(typeName))
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "You are not authorized to use this receipt type.";
                return;
            }
            string sourceType = (typeName ?? "").Trim();
            string identifierColumn;
            if (sourceType.Equals("Ota", StringComparison.OrdinalIgnoreCase))
            {
                sourceType = "Ota";
                identifierColumn = "GaleOtaNumber";
            }
            else if (sourceType.Equals("Gale", StringComparison.OrdinalIgnoreCase))
            {
                sourceType = "Gale";
                identifierColumn = "PTNNumber";
            }
            else
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "Customer lookup is available for Gale and Ota receipts only.";
                return;
            }

            var matches = Database.Table(
                @"SELECT TOP 20 CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,
                         FirstNameMr,MiddleNameMr,LastNameMr,BusinessType
                  FROM dbo.GaleOtaCustomerMaster
                  WHERE IsActive=1 AND SourceType=@SourceType AND " + identifierColumn + @"=@Identifier
                  ORDER BY CustomerMasterId",
                new SqlParameter("@SourceType", sourceType),
                new SqlParameter("@Identifier", search));
            gvCustomerLookup.DataSource = matches;
            gvCustomerLookup.DataBind();
            lblCustomerLookupMessage.CssClass = matches.Rows.Count > 0 ? "success" : "muted";
            lblCustomerLookupMessage.Text = matches.Rows.Count > 0
                ? matches.Rows.Count + " customer record(s) found."
                : "No active customer record matched that identifier.";
        }

        protected void gvCustomerLookup_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName != "UseCustomer") return;
            Security.RequireLogin();
            int customerId;
            int typeId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out customerId) ||
                !int.TryParse(ddlType.SelectedValue, out typeId))
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "Select a valid customer record.";
                return;
            }
            string typeName = Convert.ToString(Database.Scalar(
                "SELECT TypeName FROM dbo.ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId)));
            string sourceType = (typeName ?? "").Trim();
            if (sourceType.Equals("Ota", StringComparison.OrdinalIgnoreCase))
                sourceType = "Ota";
            else if (sourceType.Equals("Gale", StringComparison.OrdinalIgnoreCase))
                sourceType = "Gale";
            else
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "Customer lookup is available for Gale and Ota receipts only.";
                return;
            }

            var rows = Database.Table(
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,
                         FirstNameMr,MiddleNameMr,LastNameMr
                  FROM dbo.GaleOtaCustomerMaster
                  WHERE CustomerMasterId=@Id AND SourceType=@SourceType AND IsActive=1",
                new SqlParameter("@Id", customerId),
                new SqlParameter("@SourceType", sourceType));
            if (rows.Rows.Count != 1)
            {
                lblCustomerLookupMessage.CssClass = "error";
                lblCustomerLookupMessage.Text = "The selected customer record is no longer active.";
                return;
            }

            DataRow customer = rows.Rows[0];
            var names = new System.Collections.Generic.List<string>();
            foreach (string column in new[] { "FirstNameMr", "MiddleNameMr", "LastNameMr" })
            {
                string value = Convert.ToString(customer[column]).Trim();
                if (!string.IsNullOrWhiteSpace(value)) names.Add(value);
            }
            txtCustomer.Text = string.Join(" ", names);
            if (sourceType.Equals("Ota", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(Convert.ToString(customer["GaleOtaNumber"])))
                txtProperty.Text = Convert.ToString(customer["GaleOtaNumber"]);
            lblCustomerLookupMessage.CssClass = "success";
            lblCustomerLookupMessage.Text = "Customer name selected. Enter the mobile number manually.";
        }

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            lblMessage.Text = "";
            decimal baseAmount;
            int marketId;
            int typeId;
            if (!int.TryParse(ddlMarket.SelectedValue, out marketId) ||
                !int.TryParse(ddlType.SelectedValue, out typeId))
            { lblMessage.Text = "Select a market and receipt type."; return; }
            if (Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM Markets WHERE MarketId=@MarketId AND IsActive=1",
                new SqlParameter("@MarketId", marketId))) != 1)
            { lblMessage.Text = "Select an active market."; return; }
            if (Security.CurrentRole() == "Market Officer" &&
                Convert.ToInt32(Database.Scalar(
                    @"SELECT COUNT(*) FROM EmployeeMarketAssignment
                      WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1
                        AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE))",
                    new SqlParameter("@UserId", Security.CurrentUserId()),
                    new SqlParameter("@MarketId", marketId))) != 1)
            { lblMessage.Text = "You are not assigned to the selected market."; return; }
            int pethId;
            if (!int.TryParse(ddlPeth.SelectedValue, out pethId))
            { lblMessage.Text = "Select an active Peth."; return; }
            int parsedZoneId;
            int? zoneId = string.IsNullOrEmpty(ddlZone.SelectedValue)
                ? (int?)null
                : int.TryParse(ddlZone.SelectedValue, out parsedZoneId)
                    ? (int?)parsedZoneId
                    : null;
            if (!string.IsNullOrEmpty(ddlZone.SelectedValue) && !zoneId.HasValue)
            { lblMessage.Text = "Select an active Zone or leave it blank."; return; }
            if (Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM dbo.PethMaster WHERE PethId=@Id AND IsActive=1",
                new SqlParameter("@Id", pethId))) != 1)
            { lblMessage.Text = "Select an active Peth."; return; }
            if (zoneId.HasValue && Convert.ToInt32(Database.Scalar(
                "SELECT COUNT(*) FROM dbo.ZoneMaster WHERE ZoneId=@Id AND IsActive=1",
                new SqlParameter("@Id", zoneId.Value))) != 1)
            { lblMessage.Text = "Select an active Zone or leave it blank."; return; }
            DataTable typeTable = Database.Table(
                "SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId));
            if (typeTable.Rows.Count == 0)
            { lblMessage.Text = "Select an active receipt type."; return; }
            var tr = typeTable.Rows[0];
            string typeName = Convert.ToString(tr["TypeName"]);
            string key = typeName.Trim().ToLowerInvariant();
            if (!Security.CanAccessReceiptType(typeName))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            bool isPheriParvana = Security.IsPheriParvanaType(key);
            if (!decimal.TryParse(txtBaseAmount.Text, out baseAmount) || baseAmount <= 0)
            { lblMessage.Text = "Enter a valid base amount."; return; }
            var digits = "";
            foreach (char c in txtMobile.Text ?? "") if (char.IsDigit(c)) digits += c;
            if (digits.Length != 10) { lblMessage.Text = "Customer Mobile Number must be 10 digits."; return; }
            if (string.IsNullOrWhiteSpace(txtCustomer.Text)) { lblMessage.Text = "Customer name is required."; return; }
            if (string.IsNullOrWhiteSpace(txtProperty.Text) && !isPheriParvana)
            { lblMessage.Text = "Enter " + ltPropertyLabel.Text; return; }

            DateTime pheriValidFrom = DateTime.MinValue;
            if (isPheriParvana)
            {
                if (string.IsNullOrWhiteSpace(txtAddress.Text) ||
                    string.IsNullOrWhiteSpace(txtBusinessType.Text) ||
                    string.IsNullOrWhiteSpace(txtParticulars.Text))
                { lblMessage.Text = "Enter the applicant address, business type, and particulars."; return; }
                if (!DateTime.TryParseExact(txtDateFrom.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out pheriValidFrom))
                { lblMessage.Text = "Enter a valid Date From for Pheri Parvana."; return; }
            }
            decimal cgst, sgst, parvana;
            string overrideReason = null;
            if (key == "ota" || key == "gale")
            {
                cgst = Math.Round(baseAmount * 9m / 100m, 2);
                sgst = cgst;
                object configuredFee = Database.Scalar(
                    "SELECT ParvanaFeeAmount FROM OtaGaleParvanaConfiguration WHERE ConfigurationId=1");
                if (configuredFee == null || configuredFee == DBNull.Value)
                    throw new InvalidOperationException("The OTA/Gale Parvana fee has not been configured.");
                parvana = Convert.ToDecimal(configuredFee);
            }
            else if (isPheriParvana)
            {
                if (tr["FixedBaseAmount"] == DBNull.Value)
                {
                    cgst = 450m; sgst = 450m;
                }
                else
                {
                    decimal fixedBase = Convert.ToDecimal(tr["FixedBaseAmount"]);
                    cgst = tr["FixedCGSTAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(tr["FixedCGSTAmount"]);
                    sgst = tr["FixedSGSTAmount"] == DBNull.Value ? 0m : Convert.ToDecimal(tr["FixedSGSTAmount"]);
                    if (cgst == 0m || sgst == 0m) { lblMessage.Text = "Feri Parvana pricing is incomplete."; return; }
                    bool admin = Security.CurrentRole() == "SuperAdmin" || Security.CurrentRole() == "Admin";
                    if (!admin && baseAmount != fixedBase)
                    {
                        lblMessage.Text = "Base amount is fixed for Feri Parvana.";
                        return;
                    }
                    if (admin && baseAmount != fixedBase)
                        overrideReason = "Admin override";
                }
                parvana = 0m;
            }
            else
            {
                var gstRows = Database.Table(
                    @"SELECT TOP 1 CGSTPercent,SGSTPercent,ParvanaFeeAmount FROM GSTConfiguration
                      WHERE (MarketId=@MarketId OR MarketId IS NULL)
                        AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                        AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                      ORDER BY MarketId DESC,EffectiveFrom DESC",
                    new SqlParameter("@MarketId", marketId)).Rows;
                if (gstRows.Count == 0) { lblMessage.Text = "No active GST configuration found."; return; }
                cgst = Math.Round(baseAmount * Convert.ToDecimal(gstRows[0]["CGSTPercent"]) / 100m, 2);
                sgst = Math.Round(baseAmount * Convert.ToDecimal(gstRows[0]["SGSTPercent"]) / 100m, 2);
                parvana = Convert.ToDecimal(gstRows[0]["ParvanaFeeAmount"]);
            }
            decimal total = baseAmount + cgst + sgst + parvana;
            string paymentMode = ddlPaymentMode.SelectedValue;
            var verifiedPayment = Session["VerifiedRazorpayPayment"] as VerifiedRazorpayPayment;
            bool isVerifiedOnlinePayment = paymentMode == "Razorpay" &&
                verifiedPayment != null &&
                verifiedPayment.Receipt != null &&
                verifiedPayment.Receipt.UserId == Security.CurrentUserId() &&
                verifiedPayment.OrderId == hdnRazorpayOrderId.Value;

            if (paymentMode == "Razorpay" && !isVerifiedOnlinePayment)
            {
                var pendingReceipt = new PendingRazorpayReceipt
                {
                    UserId = Security.CurrentUserId(),
                    MarketId = marketId,
                    ReceiptTypeId = typeId,
                    TypeName = typeName,
                    CustomerMobile = digits,
                    CustomerName = txtCustomer.Text.Trim(),
                    PropertyNumber = txtProperty.Text.Trim(),
                    BaseAmount = baseAmount,
                    OverrideReason = overrideReason,
                    CGSTAmount = cgst,
                    SGSTAmount = sgst,
                    ParvanaFeeAmount = parvana,
                    TotalAmount = total,
                    ApplicantAddress = txtAddress.Text.Trim(),
                    BusinessType = txtBusinessType.Text.Trim(),
                    LicenseValidFrom = isPheriParvana ? (DateTime?)pheriValidFrom : null,
                    Particulars = txtParticulars.Text.Trim(),
                    PethId = pethId,
                    ZoneId = zoneId
                };
                StartRazorpayPayment(pendingReceipt);
                return;
            }

            if (paymentMode != "Cash" && !isVerifiedOnlinePayment)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Choose a supported payment mode.";
                return;
            }

            if (isVerifiedOnlinePayment)
            {
                var saved = verifiedPayment.Receipt;
                if (saved.MarketId != marketId || saved.ReceiptTypeId != typeId ||
                    saved.UserId != Security.CurrentUserId())
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "The verified payment does not match this receipt.";
                    return;
                }

                baseAmount = saved.BaseAmount;
                overrideReason = saved.OverrideReason;
                cgst = saved.CGSTAmount;
                sgst = saved.SGSTAmount;
                parvana = saved.ParvanaFeeAmount;
                total = saved.TotalAmount;
            }

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                bool committed = false;
                try
                {
                    using (var validate = new SqlCommand(
                        @"SELECT
                            (SELECT COUNT(*) FROM dbo.PethMaster WITH (UPDLOCK,HOLDLOCK)
                             WHERE PethId=@PethId AND IsActive=1) AS PethIsActive,
                            (SELECT COUNT(*) FROM dbo.Markets WITH (UPDLOCK,HOLDLOCK)
                             WHERE MarketId=@MarketId AND IsActive=1) AS MarketIsActive,
                            (SELECT COUNT(*) FROM dbo.ReceiptTypes WITH (UPDLOCK,HOLDLOCK)
                             WHERE ReceiptTypeId=@TypeId AND IsActive=1) AS TypeIsActive,
                            CASE WHEN @ZoneId IS NULL THEN 1 ELSE
                                (SELECT COUNT(*) FROM dbo.ZoneMaster WITH (UPDLOCK,HOLDLOCK)
                                 WHERE ZoneId=@ZoneId AND IsActive=1) END AS ZoneIsActive",
                        connection, transaction))
                    {
                        validate.Parameters.Add("@PethId", SqlDbType.Int).Value = pethId;
                        validate.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                        validate.Parameters.Add("@TypeId", SqlDbType.Int).Value = typeId;
                        validate.Parameters.Add("@ZoneId", SqlDbType.Int).Value =
                            zoneId.HasValue ? (object)zoneId.Value : DBNull.Value;
                        using (var reader = validate.ExecuteReader())
                        {
                            reader.Read();
                            if (Convert.ToInt32(reader["PethIsActive"]) != 1)
                                throw new InvalidOperationException("The selected Peth is no longer active.");
                            if (Convert.ToInt32(reader["MarketIsActive"]) != 1)
                                throw new InvalidOperationException("The selected Market is no longer active.");
                            if (Convert.ToInt32(reader["TypeIsActive"]) != 1)
                                throw new InvalidOperationException("The selected receipt type is no longer active.");
                            if (Convert.ToInt32(reader["ZoneIsActive"]) != 1)
                                throw new InvalidOperationException("The selected Zone is no longer active.");
                        }
                    }

                    int customerId;
                    using (var find = new SqlCommand("SELECT CustomerId FROM Customers WHERE MobileNumber=@Mobile", connection, transaction))
                    {
                        find.Parameters.AddWithValue("@Mobile", digits);
                        object found = find.ExecuteScalar();
                        if (found != null)
                        {
                            customerId = Convert.ToInt32(found);
                            using (var update = new SqlCommand("UPDATE Customers SET FullName=@Name,Email=COALESCE(Email,Email) WHERE CustomerId=@Id", connection, transaction))
                            { update.Parameters.AddWithValue("@Name", txtCustomer.Text.Trim()); update.Parameters.AddWithValue("@Id", customerId); update.ExecuteNonQuery(); }
                        }
                        else
                        {
                            using (var insert = new SqlCommand(
                                "INSERT INTO Customers(MobileNumber,FullName) OUTPUT INSERTED.CustomerId VALUES(@Mobile,@Name)",
                                connection, transaction))
                            { insert.Parameters.AddWithValue("@Mobile", digits); insert.Parameters.AddWithValue("@Name", txtCustomer.Text.Trim()); customerId = Convert.ToInt32(insert.ExecuteScalar()); }
                        }
                    }

                    int propertyId;
                    string otaGale = isPheriParvana
                        ? "FERI-PARVANA-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
                        : txtProperty.Text.Trim();
                    using (var findProperty = new SqlCommand(
                        "SELECT PropertyId FROM PropertyDetails WHERE MarketId=@MarketId AND OtaGaleNo=@No", connection, transaction))
                    {
                        findProperty.Parameters.AddWithValue("@MarketId", marketId);
                        findProperty.Parameters.AddWithValue("@No", otaGale);
                        object found = findProperty.ExecuteScalar();
                        if (found != null) propertyId = Convert.ToInt32(found);
                        else
                        {
                            using (var insertProperty = new SqlCommand(
                                @"INSERT INTO PropertyDetails(CustomerId,MarketId,OtaGaleNo) OUTPUT INSERTED.PropertyId
                                  VALUES(@CustomerId,@MarketId,@No)",
                                connection, transaction))
                            { insertProperty.Parameters.AddWithValue("@CustomerId", customerId); insertProperty.Parameters.AddWithValue("@MarketId", marketId); insertProperty.Parameters.AddWithValue("@No", otaGale); propertyId = Convert.ToInt32(insertProperty.ExecuteScalar()); }
                        }
                    }

                    var now = DateTime.Now;
                    int startYear = now.Month >= 4 ? now.Year : now.Year - 1;
                    string fy = startYear + "-" + ((startYear + 1) % 100).ToString("00");
                    string receiptNumber;
                    if (paymentMode == "Cash" || isVerifiedOnlinePayment)
                    {
                        using (var seq = new SqlCommand(
                            @"SELECT LastNumber FROM ReceiptSequences WITH (UPDLOCK,HOLDLOCK)
                              WHERE MarketId=@MarketId AND FinancialYear=@FY",
                            connection, transaction))
                        {
                            seq.Parameters.AddWithValue("@MarketId", marketId);
                            seq.Parameters.AddWithValue("@FY", fy);
                            object last = seq.ExecuteScalar();
                            int nextNumber;
                            if (last == null)
                            {
                                using (var insertSeq = new SqlCommand(
                                    "INSERT INTO ReceiptSequences(MarketId,FinancialYear,LastNumber) VALUES(@MarketId,@FY,1)",
                                    connection, transaction))
                                { insertSeq.Parameters.AddWithValue("@MarketId", marketId); insertSeq.Parameters.AddWithValue("@FY", fy); insertSeq.ExecuteNonQuery(); }
                                nextNumber = 1;
                            }
                            else
                            {
                                nextNumber = Convert.ToInt32(last) + 1;
                                using (var updateSeq = new SqlCommand(
                                    "UPDATE ReceiptSequences SET LastNumber=@Next WHERE MarketId=@MarketId AND FinancialYear=@FY",
                                    connection, transaction))
                                { updateSeq.Parameters.AddWithValue("@Next", nextNumber); updateSeq.Parameters.AddWithValue("@MarketId", marketId); updateSeq.Parameters.AddWithValue("@FY", fy); updateSeq.ExecuteNonQuery(); }
                            }
                            receiptNumber = fy + "-" + nextNumber.ToString("0000");
                        }
                    }
                    else
                        throw new InvalidOperationException("A receipt number is assigned only after payment succeeds.");

                    long permitId = 0;
                    if (isPheriParvana)
                    {
                        using (var permit = new SqlCommand(
                            @"INSERT INTO FeriParvanaPermits(PermitNumber,CustomerId,MarketId,BusinessType,LicenseValidFrom,LicenseValidTo,PermitDate,Status)
                              OUTPUT INSERTED.PermitId
                              VALUES(@PermitNumber,@CustomerId,@MarketId,@BusinessType,@DateFrom,@DateTo,@PermitDate,'Active')",
                            connection, transaction))
                        {
                            permit.Parameters.Add("@PermitNumber", SqlDbType.VarChar, 50).Value =
                               "PP-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
                            permit.Parameters.AddWithValue("@CustomerId", customerId);
                            permit.Parameters.AddWithValue("@MarketId", marketId);
                            permit.Parameters.AddWithValue("@BusinessType", txtBusinessType.Text.Trim());
                            permit.Parameters.AddWithValue("@DateFrom", pheriValidFrom);
                            permit.Parameters.AddWithValue("@DateTo", GetFinancialYearEnd(pheriValidFrom));
                            permit.Parameters.AddWithValue("@PermitDate", now);
                            permitId = Convert.ToInt64(permit.ExecuteScalar());
                        }
                    }

                    long receiptId;
                    using (var insertReceipt = new SqlCommand(
                        @"INSERT INTO Receipts
                          (ReceiptNumber,MarketId,ReceiptTypeId,CustomerId,PropertyId,EmployeeUserId,IssueDate,FinancialYear,
                           BaseAmount,BaseAmountOverrideReason,CGSTAmount,SGSTAmount,ParvanaFeeAmount,TotalAmount,
                           AmountInWords,PaymentMode,Status,FeriParvanaPermitId,ApplicantAddress,PethId,ZoneId)
                          OUTPUT INSERTED.ReceiptId
                          VALUES
                          (@Number,@MarketId,@TypeId,@CustomerId,@PropertyId,@UserId,SYSUTCDATETIME(),@FY,
                           @Base,@Reason,@CGST,@SGST,@Parvana,@Total,@Words,@Mode,@Status,@PermitId,@Address,@PethId,@ZoneId)",
                        connection, transaction))
                    {
                        insertReceipt.Parameters.AddWithValue("@Number", receiptNumber);
                        insertReceipt.Parameters.AddWithValue("@MarketId", marketId);
                        insertReceipt.Parameters.AddWithValue("@TypeId", typeId);
                        insertReceipt.Parameters.AddWithValue("@CustomerId", customerId);
                        insertReceipt.Parameters.AddWithValue("@PropertyId", propertyId);
                        insertReceipt.Parameters.AddWithValue("@UserId", Security.CurrentUserId());
                        insertReceipt.Parameters.AddWithValue("@FY", fy);
                        insertReceipt.Parameters.AddWithValue("@Base", baseAmount);
                        insertReceipt.Parameters.AddWithValue("@Reason", (object)overrideReason ?? DBNull.Value);
                        insertReceipt.Parameters.AddWithValue("@CGST", cgst);
                        insertReceipt.Parameters.AddWithValue("@SGST", sgst);
                        insertReceipt.Parameters.AddWithValue("@Parvana", parvana);
                        insertReceipt.Parameters.AddWithValue("@Total", total);
                        insertReceipt.Parameters.AddWithValue("@Words", AmountInWords(total));
                        insertReceipt.Parameters.AddWithValue("@Mode", paymentMode);
                        insertReceipt.Parameters.AddWithValue("@Status", "Paid");
                        insertReceipt.Parameters.AddWithValue("@PermitId", permitId == 0 ? (object)DBNull.Value : permitId);
                        insertReceipt.Parameters.AddWithValue("@Address", isPheriParvana ? (object)txtAddress.Text.Trim() : DBNull.Value);
                        insertReceipt.Parameters.AddWithValue("@PethId", pethId);
                        insertReceipt.Parameters.AddWithValue("@ZoneId", zoneId.HasValue ? (object)zoneId.Value : DBNull.Value);
                        receiptId = Convert.ToInt64(insertReceipt.ExecuteScalar());
                    }

                    if (permitId != 0)
                    {
                        using (var detail = new SqlCommand(
                            @"INSERT INTO ReceiptDetails(ReceiptId,AccountHeadId,Particulars,Amount)
                              SELECT @ReceiptId,FixedAccountHeadId,@Particulars,@Base
                              FROM ReceiptTypes WHERE ReceiptTypeId=@TypeId",
                            connection, transaction))
                        { detail.Parameters.AddWithValue("@ReceiptId", receiptId); detail.Parameters.AddWithValue("@TypeId", typeId); detail.Parameters.AddWithValue("@Particulars", txtParticulars.Text.Trim()); detail.Parameters.AddWithValue("@Base", baseAmount); detail.ExecuteNonQuery(); }
                    }

                    if (isVerifiedOnlinePayment)
                    {
                        string gatewayResponse = new JavaScriptSerializer().Serialize(new
                        {
                            orderResponse = verifiedPayment.Receipt.OrderResponseJson,
                            paymentId = verifiedPayment.PaymentId
                        });
                        using (var payment = new SqlCommand(
                            @"INSERT INTO Payments(ReceiptId,Gateway,TransactionId,Amount,Status,GatewayResponseJson,ConfirmedAt)
                              VALUES(@ReceiptId,'RAZORPAY',@TransactionId,@Amount,'Success',@ResponseJson,SYSUTCDATETIME())",
                            connection, transaction))
                        {
                            payment.Parameters.AddWithValue("@ReceiptId", receiptId);
                            payment.Parameters.AddWithValue("@TransactionId", verifiedPayment.OrderId);
                            payment.Parameters.AddWithValue("@Amount", total);
                            payment.Parameters.AddWithValue("@ResponseJson", gatewayResponse);
                            payment.ExecuteNonQuery();
                        }
                    }

                    AuditLogger.Write(connection, transaction, Context, "CREATE", "Receipt",
                        receiptId.ToString(), "Receipt created after payment was accepted.", null,
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "receiptNumber", receiptNumber },
                            { "receiptType", typeName },
                            { "customerId", customerId },
                            { "marketId", marketId },
                            { "pethId", pethId },
                            { "zoneId", zoneId },
                            { "totalAmount", total },
                            { "paymentMode", paymentMode },
                            { "status", "Paid" }
                        }, true, null);

                    if (isVerifiedOnlinePayment)
                    {
                        using (var complete = new SqlCommand(
                            @"UPDATE PendingReceiptPayments
                              SET Status='Completed',ReceiptDataJson=N'{}',ReceiptId=@ReceiptId,
                                  CompletedAt=SYSUTCDATETIME()
                              WHERE OrderId=@OrderId AND UserId=@UserId AND Status='Pending'",
                            connection, transaction))
                        {
                            complete.Parameters.AddWithValue("@ReceiptId", receiptId);
                            complete.Parameters.AddWithValue("@OrderId", verifiedPayment.OrderId);
                            complete.Parameters.AddWithValue("@UserId", Security.CurrentUserId());
                            if (complete.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The online payment request is no longer pending.");
                        }
                    }

                    transaction.Commit();
                    committed = true;
                    hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + receiptId);
                    hlDownloadPdf.Visible = true;
                    if (isVerifiedOnlinePayment)
                        Session.Remove("VerifiedRazorpayPayment");
                    pnlForm.Visible = false;
                    pnlResult.Visible = true;
                    ltReceiptNumber.Text = receiptNumber;
                    ltResultDetails.Text = BuildReceiptDetails(
                        baseAmount, cgst, sgst, parvana, total, isPheriParvana,
                        txtAddress.Text, txtBusinessType.Text, pheriValidFrom, txtParticulars.Text,
                        ddlPeth.SelectedItem == null ? "" : ddlPeth.SelectedItem.Text,
                        zoneId.HasValue && ddlZone.SelectedItem != null ? ddlZone.SelectedItem.Text : "");
                    if (paymentMode == "Cash" || isVerifiedOnlinePayment)
                    {
                        var smsResult = ReceiptSmsService.SendPaidReceipt(receiptId, Request.Url, false);
                        SetSmsResult(smsResult);
                    }
                }
                catch (Exception ex)
                {
                    if (!committed) transaction.Rollback();
                    AuditLogger.Write(Context,
                        committed ? "POST_PAYMENT_PROCESSING_FAILED" : "CREATE_FAILED",
                        "Receipt", null,
                        committed ? "Receipt post-payment processing failed." : "Receipt creation failed.",
                        null, null, false,
                        committed ? "Receipt was committed but subsequent processing failed."
                            : "Receipt transaction did not complete.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = committed
                        ? "Receipt was saved, but post-payment processing failed: " + ex.Message
                        : "Could not create receipt: " + ex.Message;
                }
            }
        }

        protected void btnNew_Click(object sender, EventArgs e) { Response.Redirect("~/NewReceipt.aspx"); }

        void SetSmsResult(ReceiptSmsService.SendResult result)
        {
            lblMessage.CssClass = result.Sent ? "success" : "error";
            lblMessage.Text = result.Message;
        }

        string BuildReceiptDetails(
            decimal baseAmount, decimal cgst, decimal sgst, decimal fee, decimal total,
            bool isPheriParvana, string address, string businessType, DateTime validFrom,
            string particulars, string pethName, string zoneName)
        {
            var html = new System.Text.StringBuilder();
            html.Append("<dl class=\"receipt-summary\">");
            AppendReceiptDetail(html, "Peth", pethName);
            if (!string.IsNullOrWhiteSpace(zoneName))
                AppendReceiptDetail(html, "Zone", zoneName);
            AppendReceiptDetail(html, "Base amount", "₹" + baseAmount.ToString("N2"), true);
            AppendReceiptDetail(html, "CGST", "₹" + cgst.ToString("N2"), true);
            AppendReceiptDetail(html, "SGST", "₹" + sgst.ToString("N2"), true);
            AppendReceiptDetail(html, "Fee", "₹" + fee.ToString("N2"), true);
            html.Append("<div class=\"receipt-detail-row receipt-total\"><dt>Total</dt><dd>₹")
                .Append(total.ToString("N2"))
                .Append("</dd></div>");

            if (isPheriParvana)
            {
                AppendReceiptDetail(html, "Applicant address", address);
                AppendReceiptDetail(html, "Business type", businessType);
                AppendReceiptDetail(html, "Validity",
                    validFrom.ToString("dd-MM-yyyy") + " to " + GetFinancialYearEnd(validFrom).ToString("dd-MM-yyyy"));
                AppendReceiptDetail(html, "Particulars", particulars);
            }

            html.Append("</dl>");
            if (isPheriParvana)
            {
                html.Append("<p class=\"receipt-notice\"><strong>Notice:</strong> Morning 6:00 AM to 11:00 AM, ")
                    .Append("Evening 4:00 PM to 10:00 PM. Apart from these hours, all handcarts must be kept ")
                    .Append("at their respective residences in accordance with Section 386(2).</p>");
            }
            return html.ToString();
        }

        static void AppendReceiptDetail(System.Text.StringBuilder html, string label, string value, bool isAmount = false)
        {
            html.Append("<div class=\"receipt-detail-row\"><dt>")
                .Append(System.Web.HttpUtility.HtmlEncode(label))
                .Append("</dt><dd");
            if (isAmount)
                html.Append(" class=\"receipt-money\"");
            html.Append(">")
                .Append(System.Web.HttpUtility.HtmlEncode(value ?? ""))
                .Append("</dd></div>");
        }

        void StartRazorpayPayment(PendingRazorpayReceipt receipt)
        {
            try
            {
                Database.Execute(
                    @"UPDATE PendingReceiptPayments
                      SET Status='Expired',ReceiptDataJson=N'{}'
                      WHERE Status='Pending' AND CreatedAt<DATEADD(DAY,-1,SYSUTCDATETIME())");
                string reference = "PAY-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
                var gateway = RazorpayGateway.CreateOrder(0, receipt.TotalAmount, reference);
                receipt.OrderId = gateway.OrderId;
                receipt.OrderResponseJson = gateway.ResponseJson;

                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    using (var insert = new SqlCommand(
                        @"INSERT INTO PendingReceiptPayments(OrderId,UserId,ReceiptDataJson,Status)
                          VALUES(@OrderId,@UserId,@ReceiptDataJson,'Pending')",
                        connection, transaction))
                    {
                        insert.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = gateway.OrderId;
                        insert.Parameters.Add("@UserId", SqlDbType.Int).Value = receipt.UserId;
                        insert.Parameters.Add("@ReceiptDataJson", SqlDbType.NVarChar, -1).Value =
                            new JavaScriptSerializer().Serialize(receipt);
                        insert.ExecuteNonQuery();
                    }
                    AuditLogger.Write(connection, transaction, Context, "PAYMENT_INITIATED",
                        "OnlinePayment", gateway.OrderId,
                        "Online payment was initiated; no receipt has been created yet.", null,
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "amount", receipt.TotalAmount },
                            { "status", "Pending" }
                        }, true, null);
                    transaction.Commit();
                }

                hdnRazorpayOrderId.Value = gateway.OrderId;
                pnlResult.Visible = false;
                pnlForm.Visible = true;
                lblMessage.CssClass = "success";
                lblMessage.Text = "Complete the online payment. No receipt will be created unless payment succeeds.";

                string keyId = ConfigurationManager.AppSettings["Razorpay:KeyId"];
                string script =
                    "if(typeof Razorpay==='undefined'){alert('Razorpay checkout could not load.');}" +
                    "else{var options={key:" + JavaScriptString(keyId) +
                    ",order_id:" + JavaScriptString(gateway.OrderId) +
                    ",name:'Mandai System',description:'Receipt payment'," +
                    "handler:function(response){document.getElementById('" + hdnRazorpayPaymentId.ClientID +
                    "').value=response.razorpay_payment_id;document.getElementById('" + hdnRazorpaySignature.ClientID +
                    "').value=response.razorpay_signature;document.getElementById('" + hdnRazorpayOrderId.ClientID +
                    "').value=response.razorpay_order_id||" + JavaScriptString(gateway.OrderId) +
                    ";__doPostBack('" + btnVerifyRazorpay.UniqueID + "','');}," +
                    "modal:{ondismiss:function(){document.getElementById('" + hdnRazorpayCancelled.ClientID +
                    "').value='1';__doPostBack('" + btnCancelRazorpay.UniqueID + "','');}}};" +
                    "new Razorpay(options).open();}";
                ScriptManager.RegisterStartupScript(this, GetType(), "openRazorpay", script, true);
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "PAYMENT_INITIATION_FAILED", "OnlinePayment", null,
                    "Online payment could not be initiated.", null, null, false,
                    "Gateway order creation or setup failed.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not start online payment: " + ex.Message;
            }
        }

        protected void btnCancelRazorpay_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                int updated;
                using (var command = new SqlCommand(
                    @"UPDATE PendingReceiptPayments SET Status='Cancelled',ReceiptDataJson=N'{}'
                      WHERE OrderId=@OrderId AND UserId=@UserId AND Status='Pending'",
                    connection, transaction))
                {
                    command.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = hdnRazorpayOrderId.Value;
                    command.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                    updated = command.ExecuteNonQuery();
                }
                if (updated > 0)
                    AuditLogger.Write(connection, transaction, Context, "PAYMENT_CANCELLED",
                        "OnlinePayment", hdnRazorpayOrderId.Value,
                        "User cancelled the online payment.", null,
                        new System.Collections.Generic.Dictionary<string, object> { { "status", "Cancelled" } },
                        true, null);
                transaction.Commit();
            }
            DeleteRazorpayAttempt(hdnRazorpayOrderId.Value);
            Response.Redirect("~/Dashboard.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        void DeleteRazorpayAttempt(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return;
            DataTable attempt = Database.Table(
                @"SELECT TOP 1 r.ReceiptId,r.EmployeeUserId,rt.TypeName
                  FROM Payments p
                  INNER JOIN Receipts r ON r.ReceiptId=p.ReceiptId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  WHERE p.TransactionId=@OrderId",
                new SqlParameter("@OrderId", orderId));
            if (attempt.Rows.Count == 0) return;
            DataRow row = attempt.Rows[0];
            string typeName = Convert.ToString(row["TypeName"]);
            if (!Security.CanAccessReceiptType(typeName) ||
                (Security.IsPheriParvanaType(typeName) &&
                 Convert.ToInt32(row["EmployeeUserId"]) != Security.CurrentUserId()))
                return;
            object receiptId = row["ReceiptId"];
            Database.Execute("DELETE FROM Payments WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
            Database.Execute("DELETE FROM Receipts WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
        }

        void DeleteRazorpayAttempt(long receiptId)
        {
            Database.Execute("DELETE FROM Payments WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
            Database.Execute("DELETE FROM Receipts WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
        }

        protected void btnVerifyRazorpay_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            string orderId = hdnRazorpayOrderId.Value;
            string paymentId = hdnRazorpayPaymentId.Value;
            string signature = hdnRazorpaySignature.Value;
            if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(paymentId) ||
                string.IsNullOrWhiteSpace(signature))
            {
                AuditLogger.Write(Context, "PAYMENT_VERIFICATION_FAILED", "OnlinePayment", orderId,
                    "Online payment verification details were incomplete.", null, null, false,
                    "Required verification fields were missing.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Razorpay verification details are incomplete.";
                return;
            }

            if (!RazorpayGateway.VerifySignature(orderId, paymentId, signature))
            {
                AuditLogger.Write(Context, "PAYMENT_VERIFICATION_FAILED", "OnlinePayment", orderId,
                    "Online payment signature verification failed.", null, null, false,
                    "Gateway signature verification failed.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Razorpay payment verification failed.";
                return;
            }

            DataTable intent = Database.Table(
                @"SELECT OrderId,UserId,ReceiptDataJson,Status,ReceiptId
                  FROM PendingReceiptPayments
                  WHERE OrderId=@OrderId AND UserId=@UserId",
                new SqlParameter("@OrderId", orderId),
                new SqlParameter("@UserId", Security.CurrentUserId()));
            if (intent.Rows.Count == 0)
            {
                AuditLogger.Write(Context, "PAYMENT_VERIFICATION_FAILED", "OnlinePayment", orderId,
                    "Online payment did not match a pending receipt.", null, null, false,
                    "No pending payment was found for this user and order.");
                btnVerifyLegacyRazorpay_Click(sender, e);
                return;
            }

            DataRow row = intent.Rows[0];
            string status = Convert.ToString(row["Status"]);
            if (status == "Completed" && row["ReceiptId"] != DBNull.Value)
            {
                long completedReceiptId = Convert.ToInt64(row["ReceiptId"]);
                DataTable completedReceipt = Database.Table(
                    @"SELECT r.ReceiptNumber,rt.TypeName
                      FROM Receipts r
                      INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                      WHERE r.ReceiptId=@ReceiptId AND r.EmployeeUserId=@UserId AND r.Status='Paid'",
                    new SqlParameter("@ReceiptId", completedReceiptId),
                    new SqlParameter("@UserId", Security.CurrentUserId()));
                if (completedReceipt.Rows.Count == 1 &&
                    Security.CanAccessReceiptType(Convert.ToString(completedReceipt.Rows[0]["TypeName"])))
                {
                    pnlForm.Visible = false;
                    pnlResult.Visible = true;
                    ltReceiptNumber.Text = Convert.ToString(completedReceipt.Rows[0]["ReceiptNumber"]);
                    hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + completedReceiptId);
                    hlDownloadPdf.Visible = true;
                    lblMessage.CssClass = "success";
                    lblMessage.Text = "Payment was already confirmed; no duplicate receipt was created.";
                    return;
                }
            }

            if (status != "Pending")
            {
                AuditLogger.Write(Context, "PAYMENT_VERIFICATION_FAILED", "OnlinePayment", orderId,
                    "Online payment was submitted for a request that is no longer pending.",
                    new System.Collections.Generic.Dictionary<string, object> { { "status", status } },
                    null, false, "Payment request was not pending.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "This payment request is no longer pending.";
                return;
            }

            PendingRazorpayReceipt pendingReceipt;
            try
            {
                pendingReceipt = new JavaScriptSerializer().Deserialize<PendingRazorpayReceipt>(
                    Convert.ToString(row["ReceiptDataJson"]));
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "PAYMENT_VERIFICATION_FAILED", "OnlinePayment", orderId,
                    "Saved online payment details could not be loaded.", null, null, false,
                    "Pending payment data could not be deserialized.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not load the saved payment details: " + ex.Message;
                return;
            }

            if (pendingReceipt == null ||
                pendingReceipt.UserId != Security.CurrentUserId() ||
                !Security.CanAccessReceiptType(pendingReceipt.TypeName) ||
                (Security.IsPheriParvanaType(pendingReceipt.TypeName) &&
                 !Security.IsPheriParvanaAuthorized()))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "OnlinePayment", orderId,
                    "Unauthorized attempt to complete an online receipt.", null, null, false,
                    "Payment ownership or receipt type authorization failed.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to complete this receipt.";
                return;
            }

            ddlMarket.SelectedValue = pendingReceipt.MarketId.ToString(CultureInfo.InvariantCulture);
            ddlType.SelectedValue = pendingReceipt.ReceiptTypeId.ToString(CultureInfo.InvariantCulture);
            ddlPeth.SelectedValue = pendingReceipt.PethId.ToString(CultureInfo.InvariantCulture);
            if (pendingReceipt.ZoneId.HasValue)
                ddlZone.SelectedValue = pendingReceipt.ZoneId.Value.ToString(CultureInfo.InvariantCulture);
            txtMobile.Text = pendingReceipt.CustomerMobile;
            txtCustomer.Text = pendingReceipt.CustomerName;
            txtProperty.Text = pendingReceipt.PropertyNumber;
            txtBaseAmount.Text = pendingReceipt.BaseAmount.ToString(CultureInfo.InvariantCulture);
            txtAddress.Text = pendingReceipt.ApplicantAddress;
            txtBusinessType.Text = pendingReceipt.BusinessType;
            txtDateFrom.Text = pendingReceipt.LicenseValidFrom.HasValue
                ? pendingReceipt.LicenseValidFrom.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "";
            txtDateTo.Text = pendingReceipt.LicenseValidFrom.HasValue
                ? GetFinancialYearEnd(pendingReceipt.LicenseValidFrom.Value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "";
            txtParticulars.Text = pendingReceipt.Particulars;
            ddlPaymentMode.SelectedValue = "Razorpay";
            Session["VerifiedRazorpayPayment"] = new VerifiedRazorpayPayment
            {
                OrderId = orderId,
                PaymentId = paymentId,
                Receipt = pendingReceipt
            };

            btnCreate_Click(sender, e);
        }

        protected void btnVerifyLegacyRazorpay_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            var orderId = hdnRazorpayOrderId.Value;
            var paymentId = hdnRazorpayPaymentId.Value;
            var signature = hdnRazorpaySignature.Value;
            if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(paymentId) || string.IsNullOrEmpty(signature))
            {
                DeleteRazorpayAttempt(orderId);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Razorpay verification details are incomplete.";
                return;
            }

            if (!RazorpayGateway.VerifySignature(orderId, paymentId, signature))
            {
                DeleteRazorpayAttempt(orderId);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Razorpay payment verification failed.";
                return;
            }

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                bool paymentCommitted = false;
                try
                {
                    long receiptId;
                    int marketId;
                    string financialYear;
                    string currentStatus;
                    string currentNumber;
                    string currentTypeName;
                    int receiptEmployeeUserId;
                    using (var find = new SqlCommand(
                        @"SELECT TOP 1 r.ReceiptId,r.MarketId,r.FinancialYear,r.Status,r.ReceiptNumber,
                                 r.EmployeeUserId,rt.TypeName
                          FROM Payments p INNER JOIN Receipts r ON r.ReceiptId=p.ReceiptId
                          INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                          WHERE p.TransactionId=@OrderId",
                        connection, transaction))
                    {
                        find.Parameters.AddWithValue("@OrderId", orderId);
                        using (var reader = find.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                reader.Close();
                                transaction.Rollback();
                                lblMessage.Text = "Payment does not match any receipt.";
                                return;
                            }
                            receiptId = Convert.ToInt64(reader["ReceiptId"]);
                            marketId = Convert.ToInt32(reader["MarketId"]);
                            financialYear = Convert.ToString(reader["FinancialYear"]);
                            currentStatus = Convert.ToString(reader["Status"]);
                            currentNumber = Convert.ToString(reader["ReceiptNumber"]);
                            currentTypeName = Convert.ToString(reader["TypeName"]);
                            receiptEmployeeUserId = Convert.ToInt32(reader["EmployeeUserId"]);
                            reader.Close();
                        }
                    }

                    if (!Security.CanAccessReceiptType(currentTypeName) ||
                        (Security.IsPheriParvanaType(currentTypeName) &&
                         receiptEmployeeUserId != Security.CurrentUserId()))
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "You are not authorized to process this receipt type.";
                        return;
                    }

                    if (currentStatus == "Paid")
                    {
                        transaction.Rollback();
                        pnlForm.Visible = false;
                        pnlResult.Visible = true;
                        ltReceiptNumber.Text = currentNumber;
                        hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + receiptId);
                        hlDownloadPdf.Visible = true;
                        lblMessage.CssClass = "success";
                        lblMessage.Text = "Payment was already confirmed; no duplicate SMS was sent.";
                        return;
                    }
                    if (currentStatus != "Pending")
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "This receipt is not awaiting payment confirmation.";
                        return;
                    }

                    int nextNumber;
                    using (var seq = new SqlCommand(
                        @"SELECT LastNumber FROM ReceiptSequences WITH (UPDLOCK,HOLDLOCK)
                          WHERE MarketId=@MarketId AND FinancialYear=@FY",
                        connection, transaction))
                    {
                        seq.Parameters.AddWithValue("@MarketId", marketId);
                        seq.Parameters.AddWithValue("@FY", financialYear);
                        object last = seq.ExecuteScalar();
                        nextNumber = last == null ? 1 : Convert.ToInt32(last) + 1;
                        if (last == null)
                        {
                            using (var insertSeq = new SqlCommand(
                                "INSERT INTO ReceiptSequences(MarketId,FinancialYear,LastNumber) VALUES(@MarketId,@FY,@Next)",
                                connection, transaction))
                            {
                                insertSeq.Parameters.AddWithValue("@MarketId", marketId);
                                insertSeq.Parameters.AddWithValue("@FY", financialYear);
                                insertSeq.Parameters.AddWithValue("@Next", nextNumber);
                                insertSeq.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (var updateSeq = new SqlCommand(
                                "UPDATE ReceiptSequences SET LastNumber=@Next WHERE MarketId=@MarketId AND FinancialYear=@FY",
                                connection, transaction))
                            {
                                updateSeq.Parameters.AddWithValue("@Next", nextNumber);
                                updateSeq.Parameters.AddWithValue("@MarketId", marketId);
                                updateSeq.Parameters.AddWithValue("@FY", financialYear);
                                updateSeq.ExecuteNonQuery();
                            }
                        }
                    }

                    string finalNumber = financialYear + "-" + nextNumber.ToString("0000");
                    using (var updateReceipt = new SqlCommand(
                        "UPDATE Receipts SET ReceiptNumber=@Number,Status='Paid',UpdatedAt=SYSUTCDATETIME() WHERE ReceiptId=@ReceiptId",
                        connection, transaction))
                    {
                        updateReceipt.Parameters.AddWithValue("@Number", finalNumber);
                        updateReceipt.Parameters.AddWithValue("@ReceiptId", receiptId);
                        if (updateReceipt.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The receipt could not be marked as paid.");
                    }
                    using (var updatePayment = new SqlCommand(
                        @"UPDATE Payments SET Status='Success',TransactionId=@OrderId,
                          GatewayResponseJson=COALESCE(GatewayResponseJson,'') + @PaymentInfo,ConfirmedAt=SYSUTCDATETIME()
                          WHERE ReceiptId=@ReceiptId",
                        connection, transaction))
                    {
                        updatePayment.Parameters.AddWithValue("@OrderId", orderId);
                        updatePayment.Parameters.AddWithValue("@PaymentInfo", "{\"razorpayPaymentId\":\"" + paymentId + "\"}");
                        updatePayment.Parameters.AddWithValue("@ReceiptId", receiptId);
                        updatePayment.ExecuteNonQuery();
                    }
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Receipt",
                        receiptId.ToString(), "Online payment was verified and receipt marked paid.",
                        new System.Collections.Generic.Dictionary<string, object> { { "status", currentStatus } },
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "status", "Paid" },
                            { "receiptNumber", finalNumber }
                        }, true, null);
                    transaction.Commit();
                    paymentCommitted = true;
                    pnlForm.Visible = false;
                    pnlResult.Visible = true;
                    ltReceiptNumber.Text = finalNumber;
                    hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + receiptId);
                    hlDownloadPdf.Visible = true;
                    var smsResult = ReceiptSmsService.SendPaidReceipt(receiptId, Request.Url, false);
                    SetSmsResult(smsResult);
                }
                catch (Exception ex)
                {
                    if (!paymentCommitted)
                        transaction.Rollback();
                    AuditLogger.Write(Context,
                        paymentCommitted ? "POST_PAYMENT_PROCESSING_FAILED" : "PAYMENT_VERIFICATION_FAILED",
                        paymentCommitted ? "Receipt" : "OnlinePayment",
                        paymentCommitted ? null : orderId,
                        paymentCommitted ? "Post-payment processing failed." : "Online payment could not be finalized.",
                        null, null, false,
                        paymentCommitted ? "Payment was confirmed but subsequent processing failed."
                            : "Receipt/payment transaction failed.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = paymentCommitted
                        ? "Payment was confirmed, but post-payment processing failed: " + ex.Message
                        : "Could not finalize Razorpay payment: " + ex.Message;
                }
            }
        }

        static string JavaScriptString(string value)
        {
            return "'" + (value ?? "").Replace("\\", "\\\\").Replace("'", "\\'").Replace("\r", "").Replace("\n", "\\n") + "'";
        }

        static string AmountInWords(decimal amount)
        {
            long rupees = (long)Math.Floor(amount);
            int paise = (int)Math.Round((amount - rupees) * 100m);
            return NumberWords(rupees) + " Rupees" + (paise > 0 ? " and " + NumberWords(paise) + " Paise" : "") + " Only";
        }

        static string NumberWords(long number)
        {
            if (number == 0) return "Zero";
            string[] units = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
            string[] tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };
            Func<long, string> two = n => n < 20 ? units[n] : tens[n / 10] + (n % 10 == 0 ? "" : " " + units[n % 10]);
            Func<long, string> three = n => n < 100 ? two(n) : units[n / 100] + " Hundred" + (n % 100 == 0 ? "" : " " + two(n % 100));
            string words = "";
            if (number >= 10000000) { words += three(number / 10000000) + " Crore "; number %= 10000000; }
            if (number >= 100000) { words += three(number / 100000) + " Lakh "; number %= 100000; }
            if (number >= 1000) { words += three(number / 1000) + " Thousand "; number %= 1000; }
            if (number >= 100) words += three(number);
            else if (number > 0) words += (words.Length == 0 ? "" : " ") + two(number);
            return words.Trim();
        }
    }
}
