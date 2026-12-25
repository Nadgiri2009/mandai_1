using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.UI;
using System.Web.UI.WebControls;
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
            public decimal PreviousAmount { get; set; }
            public decimal PreviousAmountPaid { get; set; }
            public decimal PreviousOutstandingAmount { get; set; }
            public decimal CurrentAmount { get; set; }
            public decimal AmountReceived { get; set; }
            public string IdempotencyKey { get; set; }
            public int? CustomerId { get; set; }
            public int? PropertyId { get; set; }
            public string PTNNumber { get; set; }
            public string GaleNumber { get; set; }
            public string CustomerBusinessType { get; set; }
            public string ApplicantAddress { get; set; }
            public string BusinessType { get; set; }
            public DateTime? LicenseValidFrom { get; set; }
            public string Particulars { get; set; }
            public string OrderId { get; set; }
            public string OrderResponseJson { get; set; }
            public int PethId { get; set; }
            public int? ZoneId { get; set; }
            public GalePropertySnapshot GaleProperty { get; set; }
        }

        [Serializable]
        private sealed class GalePropertySnapshot
        {
            public string GaleNo { get; set; }
            public string GaleLocation { get; set; }
            public string GaleOwner { get; set; }
            public string OwnerAddress { get; set; }
            public string OwnerMobileNumber { get; set; }
            public bool? GSTRegistered { get; set; }
            public string GSTIN { get; set; }
            public string RentType { get; set; }
            public decimal? RentAmount { get; set; }
        }

        private sealed class FinancialSummary
        {
            public decimal PreviousAmount { get; set; }
            public decimal PreviousAmountPaid { get; set; }
            public decimal PreviousOutstandingAmount { get; set; }
        }

        [Serializable]
        private sealed class Market2Rate
        {
            public decimal? CurrentRent { get; set; }
            public decimal? CurrentCst { get; set; }
            public decimal? CurrentGst { get; set; }
            public decimal? CurrentParvanaFee { get; set; }
        }

        [Serializable]
        private sealed class VerifiedRazorpayPayment
        {
            public string OrderId { get; set; }
            public string PaymentId { get; set; }
            public PendingRazorpayReceipt Receipt { get; set; }
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            txtBaseAmount.ReadOnly = false;
        }

        protected override void OnPreRender(EventArgs e)
        {
            if (Security.CanCreateReceipt())
                ApplyReceiptFieldConfiguration();
            base.OnPreRender(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!Security.CanCreateReceipt())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "NewReceipt", null,
                    "Unauthorized attempt to open receipt creation.",
                    null, null, false, "Receipt creation role required.");
                Response.StatusCode = 403;
                Response.SuppressContent = true;
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            btnCreate.Enabled = true;
            if (!IsPostBack)
            {
                ViewState["ReceiptPaymentIdempotencyKey"] = Guid.NewGuid().ToString("N");
                txtEmployee.Text = Security.CurrentName();
                DateTime financialYearStart = GetFinancialYearStart(DateTime.Today);
                txtDateFrom.Text = financialYearStart.ToString("yyyy-MM-dd");
                txtDateTo.Text = GetFinancialYearEnd(financialYearStart).ToString("yyyy-MM-dd");
                txtBaseAmount.ReadOnly = false;
                LoadMarkets();
                LoadTypes();
                LoadPeth();
                LoadZones();
            }
        }

        bool RequireReceiptCreationPermission()
        {
            if (Security.CanCreateReceipt())
                return true;
            AuditLogger.Write(Context, "ACCESS_DENIED", "NewReceipt", null,
                "Unauthorized receipt workflow action.", null, null, false,
                "Receipt.Create is required.");
            Response.StatusCode = 403;
            lblMessage.CssClass = "error";
            lblMessage.Text = "You are not authorized to create receipts.";
            return false;
        }

        void ApplyReceiptFieldConfiguration()
        {
            DataTable fields = Database.Table(
                @"SELECT FieldKey,FieldLabel,FieldType,IsVisible,IsRequired,DisplayOrder,
                         ConditionFieldKey,ConditionValue,IsSystemRequired
                  FROM dbo.ReceiptFieldConfiguration
                  ORDER BY DisplayOrder,FieldKey");
            foreach (DataRow field in fields.Rows)
            {
                string key = Convert.ToString(field["FieldKey"]);
                string controlId;
                string labelId;
                string panelId;
                GetReceiptFieldControls(key, out panelId, out labelId, out controlId);

                var panel = string.IsNullOrEmpty(panelId)
                    ? null
                    : FindReceiptControl(panelId) as Panel;
                var label = string.IsNullOrEmpty(labelId)
                    ? null
                    : FindReceiptControl(labelId) as Label;
                var control = string.IsNullOrEmpty(controlId)
                    ? null
                    : FindReceiptControl(controlId) as WebControl;

                bool required = Convert.ToBoolean(field["IsRequired"]);
                bool visible = Convert.ToBoolean(field["IsVisible"]) &&
                    ReceiptFieldConditionMatches(field);
                if (panel != null)
                {
                    panel.Visible = panel.Visible && visible;
                    panel.Attributes["style"] = "order:" +
                        Convert.ToInt32(field["DisplayOrder"]).ToString(CultureInfo.InvariantCulture) + ";";
                }
                if (label != null)
                    label.Text = Convert.ToString(field["FieldLabel"]) + (required ? " *" : "");
                if (control != null)
                {
                    control.Attributes.Remove("required");
                    if (required)
                        control.Attributes["required"] = "required";
                    control.Attributes["aria-required"] = required ? "true" : "false";
                    var textBox = control as TextBox;
                    if (textBox != null)
                        ApplyConfiguredTextMode(textBox, Convert.ToString(field["FieldType"]));
                }
            }
        }

        void GetReceiptFieldControls(string fieldKey, out string panelId, out string labelId, out string controlId)
        {
            panelId = null;
            labelId = null;
            controlId = null;
            switch (fieldKey)
            {
                case "PTNNumber":
                    panelId = "pnlCustomerIdentity"; labelId = "lblPtnField"; controlId = "txtCustomerPtn"; break;
                case "Market":
                    panelId = "pnlMarketField"; labelId = "lblMarketField"; controlId = "ddlMarket"; break;
                case "ReceiptType":
                    panelId = "pnlTypeField"; labelId = "lblTypeField"; controlId = "ddlType"; break;
                case "Peth":
                    panelId = "pnlPethField"; labelId = "lblPethField"; controlId = "ddlPeth"; break;
                case "Zone":
                    panelId = "pnlZoneField"; labelId = "lblZoneField"; controlId = "ddlZone"; break;
                case "SourceNumber":
                    panelId = "pnlProperty"; labelId = "lblPropertyLabel"; controlId = "txtProperty"; break;
                case "CustomerName":
                    panelId = "pnlCustomerField"; labelId = "lblCustomerField"; controlId = "txtCustomer"; break;
                case "CustomerMobile":
                    panelId = "pnlMobileField"; labelId = "lblMobileField"; controlId = "txtMobile"; break;
                case "BusinessType":
                    panelId = "pnlCustomerBusinessType"; labelId = "lblBusinessTypeField"; controlId = "txtCustomerBusinessType"; break;
                case "PropertyAddress":
                    panelId = "pnlAddressField"; labelId = "lblAddressField"; controlId = "txtAddress"; break;
                case "BaseAmount":
                    labelId = "lblBaseAmount"; controlId = "txtBaseAmount"; break;
                case "PaymentMode":
                    panelId = "pnlPaymentModeField"; labelId = "lblPaymentModeField"; controlId = "ddlPaymentMode"; break;
            }
        }

        Control FindReceiptControl(string id)
        {
            Control control = pnlForm.FindControl(id);
            return control ?? FindControl(id);
        }

        bool ReceiptFieldConditionMatches(DataRow field)
        {
            string conditionField = Convert.ToString(field["ConditionFieldKey"]);
            string conditionValue = Convert.ToString(field["ConditionValue"]);
            if (string.IsNullOrWhiteSpace(conditionField) || string.IsNullOrWhiteSpace(conditionValue))
                return true;
            if (!string.Equals(conditionField, "ReceiptType", StringComparison.OrdinalIgnoreCase))
                return false;

            string selectedType = ddlType.SelectedItem == null ? "" : ddlType.SelectedItem.Text.Trim();
            foreach (string condition in conditionValue.Split('|'))
            {
                string expected = condition.Trim();
                if (expected.Equals("FERI", StringComparison.OrdinalIgnoreCase) &&
                    Security.IsPheriParvanaType(selectedType))
                    return true;
                if (expected.Equals(selectedType, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        static void ApplyConfiguredTextMode(TextBox textBox, string fieldType)
        {
            switch ((fieldType ?? "").Trim())
            {
                case "Phone":
                    textBox.TextMode = TextBoxMode.Phone;
                    break;
                case "Money":
                    textBox.TextMode = TextBoxMode.Number;
                    textBox.Attributes["step"] = "0.01";
                    break;
                case "Date":
                    textBox.TextMode = TextBoxMode.Date;
                    break;
                case "Multiline":
                    textBox.TextMode = TextBoxMode.MultiLine;
                    break;
                default:
                    textBox.TextMode = TextBoxMode.SingleLine;
                    break;
            }
        }

        void SetPropertyFieldLabel(string text)
        {
            var label = FindReceiptControl("lblPropertyLabel") as Label;
            if (label != null)
                label.Text = text;
        }

        string GetPropertyFieldLabel()
        {
            var label = FindReceiptControl("lblPropertyLabel") as Label;
            return label == null ? "Property / Source Number" : label.Text;
        }

        bool ValidateConfiguredRequiredFields()
        {
            DataTable requiredFields = Database.Table(
                @"SELECT FieldKey,FieldLabel,ConditionFieldKey,ConditionValue
                  FROM dbo.ReceiptFieldConfiguration
                  WHERE IsVisible=1 AND IsRequired=1
                  ORDER BY DisplayOrder,FieldKey");
            foreach (DataRow field in requiredFields.Rows)
            {
                string key = Convert.ToString(field["FieldKey"]);
                if (key == "PTNNumber" &&
                    !string.Equals(ddlType.SelectedItem == null ? "" : ddlType.SelectedItem.Text,
                        "Ota", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ddlType.SelectedItem == null ? "" : ddlType.SelectedItem.Text,
                        "Gale", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!ReceiptFieldConditionMatches(field))
                    continue;

                string value;
                switch (key)
                {
                    case "PTNNumber": value = txtCustomerPtn.Text; break;
                    case "Market": value = ddlMarket.SelectedValue; break;
                    case "ReceiptType": value = ddlType.SelectedValue; break;
                    case "Peth": value = ddlPeth.SelectedValue; break;
                    case "Zone": value = ddlZone.SelectedValue; break;
                    case "SourceNumber": value = txtProperty.Text; break;
                    case "CustomerName": value = txtCustomer.Text; break;
                    case "CustomerMobile": value = txtMobile.Text; break;
                    case "BusinessType":
                        value = pnlFeri.Visible ? txtBusinessType.Text : txtCustomerBusinessType.Text;
                        break;
                    case "PropertyAddress": value = txtAddress.Text; break;
                    case "BaseAmount": value = txtBaseAmount.Text; break;
                    case "PaymentMode": value = ddlPaymentMode.SelectedValue; break;
                    default: continue;
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Enter " + Convert.ToString(field["FieldLabel"]) + ".";
                    return false;
                }
            }
            return true;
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
            var sql = "SELECT MarketId,MarketName FROM Markets WHERE IsActive=1";
            var parameters = new SqlParameter[] { };
            if (Security.IsMarketScopedRole())
            {
                sql += @" AND MarketId IN (SELECT MarketId FROM EmployeeMarketAssignment
                          WHERE UserId=@UserId AND IsActive=1
                            AND AssignedFrom<=CAST(SYSUTCDATETIME() AS DATE)
                            AND (AssignedTo IS NULL OR AssignedTo>=CAST(SYSUTCDATETIME() AS DATE)))";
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
                      AND (LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale','hawker')
                           OR ReceiptTypeId=(
                               SELECT TOP 1 ReceiptTypeId FROM ReceiptTypes
                               WHERE IsActive=1
                                 AND LOWER(LTRIM(RTRIM(TypeName))) IN ('receipt','pheri parvana','feri parvana')
                               ORDER BY CASE LOWER(LTRIM(RTRIM(TypeName)))
                                   WHEN 'pheri parvana' THEN 0 WHEN 'feri parvana' THEN 1 ELSE 2 END))
                    ORDER BY CASE WHEN LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale') THEN 0 ELSE 1 END,TypeName"
                : @"SELECT ReceiptTypeId,TypeName FROM ReceiptTypes
                    WHERE IsActive=1 AND LOWER(LTRIM(RTRIM(TypeName))) IN ('ota','gale','hawker')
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

        protected void ddlMarket_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!RequireReceiptCreationPermission())
                return;
            hfPropertyId.Value = "";
            SuggestAmount();
            if (!pnlFeri.Visible && !string.IsNullOrWhiteSpace(txtCustomerPtn.Text))
                LookupCustomerByPtn();
            else
                RefreshCustomerFinancialSummary();
        }
        protected void ddlType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!RequireReceiptCreationPermission())
                return;
            pnlFeri.Visible = false;
            pnlProperty.Visible = true;
            pnlCustomerIdentity.Visible = true;
            pnlGaleNumber.Visible = true;
            pnlCustomerBusinessType.Visible = true;
            SetPropertyFieldLabel("OTA/Gale No.");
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
            txtBaseAmount.ReadOnly = key == "hawker" || Security.IsPheriParvanaType(key);
            pnlFeri.Visible = Security.IsPheriParvanaType(key);
            pnlProperty.Visible = !pnlFeri.Visible;
            if (key == "hawker")
                SetPropertyFieldLabel("Hawker/Property No.");
            if (key == "ota")
            {
                SetPropertyFieldLabel("OTA No.");
            }
            if (key == "gale")
            {
                SetPropertyFieldLabel("GALE No. (enter the existing source value)");
            }
            if (pnlFeri.Visible)
            {
                pnlCustomerIdentity.Visible = false;
                pnlGaleNumber.Visible = false;
                pnlCustomerBusinessType.Visible = false;
            }
            SuggestAmount();
            if (!pnlFeri.Visible && !string.IsNullOrWhiteSpace(txtCustomerPtn.Text))
                LookupCustomerByPtn();
        }

        void SuggestAmount()
        {
            txtBaseAmount.Text = "";
            ltBreakdown.Text = "";
            UpdateFinancialSummaryCurrentAmount(0m);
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
            txtBaseAmount.ReadOnly = key == "hawker" || Security.IsPheriParvanaType(key);
            if (!Security.CanAccessReceiptType(typeName))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            string createPermission = Security.IsPheriParvanaType(typeName)
                ? "PheriParvana.Create" : "Receipt.Create";
            if (!Security.HasPermission(createPermission))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            if (Security.IsPheriParvanaType(key))
            {
                if (row["FixedBaseAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedBaseAmount"]) <= 0m ||
                    row["FixedCGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedCGSTAmount"]) <= 0m ||
                    row["FixedSGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedSGSTAmount"]) <= 0m)
                {
                    ShowFixedReceiptPricingConfigurationMessage();
                    return;
                }
                txtBaseAmount.Text = Convert.ToDecimal(row["FixedBaseAmount"]).ToString("0.00");
                UpdateBreakdownPreview();
                return;
            }
            if (key == "hawker" &&
                (row["FixedBaseAmount"] == DBNull.Value ||
                 Convert.ToDecimal(row["FixedBaseAmount"]) <= 0m))
                throw new InvalidOperationException("The Hawker amount has not been configured.");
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
            ltBreakdown.Text = "";
            decimal baseAmount;
            if (!TryParseBaseAmount(txtBaseAmount.Text, out baseAmount) || baseAmount <= 0)
                baseAmount = 0m;
            if (string.IsNullOrEmpty(ddlMarket.SelectedValue) || string.IsNullOrEmpty(ddlType.SelectedValue))
            {
                UpdateFinancialSummaryCurrentAmount(0m);
                return;
            }
            int marketId = Convert.ToInt32(ddlMarket.SelectedValue);
            int typeId = Convert.ToInt32(ddlType.SelectedValue);
            DataTable typeTable = Database.Table(
                "SELECT TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount,FixedAccountHeadId FROM ReceiptTypes WHERE ReceiptTypeId=@Id AND IsActive=1",
                new SqlParameter("@Id", typeId));
            if (typeTable.Rows.Count == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select an active receipt type.";
                UpdateFinancialSummaryCurrentAmount(0m);
                return;
            }
            var row = typeTable.Rows[0];
            string key = Convert.ToString(row["TypeName"]).Trim().ToLowerInvariant();
            if (!Security.CanAccessReceiptType(Convert.ToString(row["TypeName"])))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                UpdateFinancialSummaryCurrentAmount(0m);
                return;
            }
            decimal cgst, sgst, parvana;
            decimal cgstRate = 0m, sgstRate = 0m, fixedCgst = 0m, fixedSgst = 0m;
            bool hasConfiguredCgstRate = false, hasConfiguredSgstRate = false;
            string calculationMode = "percent";
            if (key == "hawker")
            {
                if (row["FixedBaseAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedBaseAmount"]) <= 0m)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "The Hawker amount has not been configured.";
                    UpdateFinancialSummaryCurrentAmount(0m);
                    return;
                }
                baseAmount = Convert.ToDecimal(row["FixedBaseAmount"]);
                txtBaseAmount.Text = baseAmount.ToString("0.00", CultureInfo.InvariantCulture);
                calculationMode = "fixed";
                cgst = 0m;
                sgst = 0m;
                parvana = 0m;
                SetFinancialSummary(new FinancialSummary(), baseAmount);
            }
            else if (key == "ota" || key == "gale")
            {
                Market2Rate market2Rate = ViewState["Market2Rate"] as Market2Rate;
                if (!TryLoadOtaGaleTaxRates(marketId, market2Rate, out cgstRate, out sgstRate))
                {
                    ShowOtaGaleTaxConfigurationMessage();
                    UpdateFinancialSummaryCurrentAmount(0m);
                    return;
                }
                hasConfiguredCgstRate = true;
                hasConfiguredSgstRate = true;
                cgst = RoundMarket2TaxAmount(baseAmount, cgstRate);
                sgst = RoundMarket2TaxAmount(baseAmount, sgstRate);
                if (market2Rate != null && market2Rate.CurrentParvanaFee.HasValue)
                    parvana = market2Rate.CurrentParvanaFee.Value;
                else if (!TryLoadOtaGaleParvanaFee(out parvana))
                {
                    ShowOtaGaleFeeConfigurationMessage();
                    UpdateFinancialSummaryCurrentAmount(0m);
                    return;
                }
            }
            else if (key == "receipt" || key == "pheri parvana" || key == "feri parvana")
            {
                if (row["FixedBaseAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedBaseAmount"]) <= 0m ||
                    row["FixedCGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedCGSTAmount"]) <= 0m ||
                    row["FixedSGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(row["FixedSGSTAmount"]) <= 0m)
                {
                    ShowFixedReceiptPricingConfigurationMessage();
                    UpdateFinancialSummaryCurrentAmount(0m);
                    return;
                }
                calculationMode = "fixed";
                cgst = Convert.ToDecimal(row["FixedCGSTAmount"]);
                sgst = Convert.ToDecimal(row["FixedSGSTAmount"]);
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
                if (gst.Count == 0)
                {
                    lblMessage.Text = "No active GST configuration found.";
                    UpdateFinancialSummaryCurrentAmount(0m);
                    return;
                }
                cgstRate = Convert.ToDecimal(gst[0]["CGSTPercent"]);
                sgstRate = Convert.ToDecimal(gst[0]["SGSTPercent"]);
                hasConfiguredCgstRate = true;
                hasConfiguredSgstRate = true;
                cgst = Math.Round(baseAmount * cgstRate / 100m, 2);
                sgst = Math.Round(baseAmount * sgstRate / 100m, 2);
                parvana = Convert.ToDecimal(gst[0]["ParvanaFeeAmount"]);
            }
            btnCreate.Enabled = true;
            var total = baseAmount + cgst + sgst + parvana;
            string cgstLabel = key == "hawker"
                ? "CGST (0%)"
                : calculationMode == "percent" && hasConfiguredCgstRate
                    ? "CGST (" + cgstRate.ToString("0.##", CultureInfo.InvariantCulture) + "%)"
                    : "CGST";
            string sgstLabel = key == "hawker"
                ? "SGST (0%)"
                : calculationMode == "percent" && hasConfiguredSgstRate
                    ? "SGST (" + sgstRate.ToString("0.##", CultureInfo.InvariantCulture) + "%)"
                    : "SGST";
            ltBreakdown.Text = string.Format(CultureInfo.InvariantCulture,
                "<tr class=\"receipt-rate-detail\" data-calculation-mode=\"{0}\" data-cgst-rate=\"{1:G29}\" data-sgst-rate=\"{2:G29}\" data-fixed-cgst=\"{3:0.00}\" data-fixed-sgst=\"{4:0.00}\" data-fee=\"{5:0.00}\">" +
                "<th scope=\"row\">{10}</th><td><div class=\"receipt-money-cell\">&#8377;<span data-breakdown-value=\"cgst\" aria-live=\"polite\">{6}</span></div></td></tr>" +
                "<tr class=\"receipt-rate-detail\"><th scope=\"row\">{11}</th><td><div class=\"receipt-money-cell\">&#8377;<span data-breakdown-value=\"sgst\" aria-live=\"polite\">{7}</span></div></td></tr>" +
                "<tr class=\"receipt-rate-detail\"><th scope=\"row\">Additional Fee</th><td><div class=\"receipt-money-cell\">&#8377;<span data-breakdown-value=\"fee\" aria-live=\"polite\">{8}</span></div></td></tr>" +
                "<tr class=\"receipt-rate-subtotal\"><th scope=\"row\">Current Amount</th><td><div class=\"receipt-money-cell\">&#8377;<strong id=\"currentAmountSummary\" data-breakdown-value=\"total\" aria-live=\"polite\">{9}</strong></div></td></tr>",
                calculationMode, cgstRate, sgstRate, fixedCgst, fixedSgst, parvana,
                FormatIndianAmount(cgst), FormatIndianAmount(sgst), FormatIndianAmount(parvana),
                FormatIndianAmount(total), cgstLabel, sgstLabel);
            UpdateFinancialSummaryCurrentAmount(total);
        }

        void ShowOtaGaleFeeConfigurationMessage()
        {
            const string message = "The OTA/Gale Parvana fee is not configured. Ask an administrator to enter the approved fee in Master > OTA/Gale Parvana Fee before creating this receipt.";
            lblMessage.CssClass = "error";
            lblMessage.Text = message;
            ltBreakdown.Text = "<tr><td colspan=\"2\"><span class=\"error\" role=\"alert\">" +
                System.Web.HttpUtility.HtmlEncode(message) + "</span></td></tr>";
            btnCreate.Enabled = false;
        }

        void ShowFixedReceiptPricingConfigurationMessage()
        {
            const string message = "Fixed receipt pricing is not fully configured. Ask an administrator to set the base amount, CGST, and SGST in Receipt Types before creating this receipt.";
            lblMessage.CssClass = "error";
            lblMessage.Text = message;
            ltBreakdown.Text = "<tr><td colspan=\"2\"><span class=\"error\" role=\"alert\">" +
                System.Web.HttpUtility.HtmlEncode(message) + "</span></td></tr>";
            btnCreate.Enabled = false;
        }

        void ShowOtaGaleTaxConfigurationMessage()
        {
            const string message = "No complete OTA/GALE tax rates are available for this market. Ask an administrator to configure the approved GST rates before creating this receipt.";
            lblMessage.CssClass = "error";
            lblMessage.Text = message;
            ltBreakdown.Text = "<tr><td colspan=\"2\"><span class=\"error\" role=\"alert\">" +
                System.Web.HttpUtility.HtmlEncode(message) + "</span></td></tr>";
            btnCreate.Enabled = false;
        }

        static bool TryLoadOtaGaleTaxRates(int marketId, Market2Rate market2Rate,
            out decimal cgstRate, out decimal sgstRate)
        {
            if (market2Rate != null &&
                market2Rate.CurrentRent.HasValue && market2Rate.CurrentRent.Value > 0m &&
                market2Rate.CurrentCst.HasValue && market2Rate.CurrentCst.Value >= 0m &&
                market2Rate.CurrentGst.HasValue && market2Rate.CurrentGst.Value >= 0m)
            {
                cgstRate = market2Rate.CurrentCst.Value / market2Rate.CurrentRent.Value * 100m;
                sgstRate = market2Rate.CurrentGst.Value / market2Rate.CurrentRent.Value * 100m;
                return true;
            }

            var configuredRates = Database.Table(
                @"SELECT TOP 1 CGSTPercent,SGSTPercent
                  FROM dbo.GSTConfiguration
                  WHERE (MarketId=@MarketId OR MarketId IS NULL)
                    AND EffectiveFrom<=CAST(SYSUTCDATETIME() AS DATE)
                    AND (EffectiveTo IS NULL OR EffectiveTo>=CAST(SYSUTCDATETIME() AS DATE))
                  ORDER BY MarketId DESC,EffectiveFrom DESC",
                new SqlParameter("@MarketId", marketId));
            if (configuredRates.Rows.Count > 0)
            {
                decimal? configuredCgst = DbDecimal(configuredRates.Rows[0]["CGSTPercent"]);
                decimal? configuredSgst = DbDecimal(configuredRates.Rows[0]["SGSTPercent"]);
                if (configuredCgst.HasValue && configuredCgst.Value >= 0m &&
                    configuredSgst.HasValue && configuredSgst.Value >= 0m)
                {
                    cgstRate = configuredCgst.Value;
                    sgstRate = configuredSgst.Value;
                    return true;
                }
            }

            cgstRate = 0m;
            sgstRate = 0m;
            return false;
        }

        static decimal RoundMarket2TaxAmount(decimal baseAmount, decimal rate)
        {
            return Math.Round(baseAmount * rate / 100m, 0, MidpointRounding.AwayFromZero);
        }

        static bool TryLoadOtaGaleParvanaFee(out decimal fee)
        {
            object configuredFee = Database.Scalar(
                "SELECT ParvanaFeeAmount FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId=1");
            if (configuredFee == null || configuredFee == DBNull.Value)
            {
                fee = 0m;
                return false;
            }
            fee = Convert.ToDecimal(configuredFee);
            return true;
        }

        Market2Rate LoadMarket2Rate(string ptnNumber, string sourceType, string propertyNumber)
        {
            if (string.IsNullOrWhiteSpace(ptnNumber) ||
                (!string.Equals(sourceType, "Ota", StringComparison.OrdinalIgnoreCase) &&
                 !string.Equals(sourceType, "Gale", StringComparison.OrdinalIgnoreCase)))
                return null;

            var matches = Database.Table(
                @";WITH LatestMarket2Import AS
                  (
                      SELECT TOP 1 h.ImportId
                      FROM dbo.MasterImportHistory h
                      INNER JOIN dbo.ExcelImportBatch b
                        ON b.BatchId=h.BatchId AND b.Status='Imported'
                      WHERE h.MasterType='Market2' AND h.Status='Committed'
                      ORDER BY h.ImportId DESC
                  )
                  SELECT TOP 2
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentRent')) AS CurrentRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentCst')) AS CurrentCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentGst')) AS CurrentGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentParvanaFee')) AS CurrentParvanaFee
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN dbo.MasterImportHistory h ON h.BatchId=s.BatchId
                  INNER JOIN LatestMarket2Import latest ON latest.ImportId=h.ImportId
                  WHERE s.IsValid=1 AND s.IsImported=1 AND h.MasterType='Market2'
                    AND h.Status='Committed'
                    AND JSON_VALUE(s.RecordJson,'$.RecordKind')=@SourceType
                    AND NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.PTNNumber'))),'')=@PTNNumber
                    AND (@SourceType<>'Ota' OR @PropertyNumber IS NULL OR
                         NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.GalaOteNumber'))),'')=@PropertyNumber)
                  ORDER BY s.WorksheetRow",
                new SqlParameter("@SourceType", SqlDbType.VarChar, 10) { Value = sourceType },
                new SqlParameter("@PTNNumber", SqlDbType.NVarChar, 30) { Value = ptnNumber.Trim() },
                new SqlParameter("@PropertyNumber", SqlDbType.NVarChar, 30)
                {
                    Value = string.IsNullOrWhiteSpace(propertyNumber)
                        ? (object)DBNull.Value
                        : propertyNumber.Trim()
                });
            if (matches.Rows.Count != 1)
                return null;

            DataRow row = matches.Rows[0];
            return new Market2Rate
            {
                CurrentRent = DbDecimal(row["CurrentRent"]),
                CurrentCst = DbDecimal(row["CurrentCst"]),
                CurrentGst = DbDecimal(row["CurrentGst"]),
                CurrentParvanaFee = DbDecimal(row["CurrentParvanaFee"])
            };
        }

        static decimal? DbDecimal(object value)
        {
            return value == null || value == DBNull.Value
                ? (decimal?)null
                : Convert.ToDecimal(value);
        }

        protected void txtCustomerPtn_TextChanged(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!RequireReceiptCreationPermission())
                return;
            LookupCustomerByPtn();
        }

        void LookupCustomerByPtn()
        {
            string ptnNumber = (txtCustomerPtn.Text ?? "").Trim();
            txtCustomerPtn.Text = ptnNumber;
            lblMessage.Text = "";
            ClearCustomerLookupDetails();
            if (string.IsNullOrWhiteSpace(ptnNumber))
            {
                ddlMarket.Enabled = true;
                ddlType.Enabled = true;
                return;
            }
            ddlMarket.ClearSelection();
            if (ddlMarket.Items.Count > 0) ddlMarket.SelectedIndex = 0;
            ddlType.ClearSelection();
            if (ddlType.Items.Count > 0) ddlType.SelectedIndex = 0;
            ddlMarket.Enabled = false;
            ddlType.Enabled = false;

            DataTable matches = SearchCustomers(ptnNumber, "PTN");
            DataRow customer = SelectCustomerLookupResult(matches);
            if (customer == null)
            {
                lblMessage.CssClass = "error";
                bool hasMarket2Match = false;
                if (matches.Columns.Contains("IsMarket2"))
                {
                    foreach (DataRow match in matches.Rows)
                    {
                        if (match["IsMarket2"] != DBNull.Value &&
                            Convert.ToBoolean(match["IsMarket2"]))
                        {
                            hasMarket2Match = true;
                            break;
                        }
                    }
                }
                lblMessage.Text = matches.Rows.Count == 0
                    ? "No active customer record was found for this PTN Number."
                    : hasMarket2Match
                        ? "Multiple Market-2 records match this PTN. Verify the source category and identification number before continuing."
                        : "This PTN Number has multiple customer or property mappings. Verify the Market and existing property number.";
                return;
            }

            string recordType = DbText(customer["SourceType"]);
            if (!string.Equals(recordType, "Gale", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(recordType, "Ota", StringComparison.OrdinalIgnoreCase))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "This PTN has no supported Gale or OTA source classification.";
                return;
            }
            int? mappedMarketId = matches.Columns.Contains("MarketId")
                ? DbInt(customer["MarketId"])
                : null;
            if (!mappedMarketId.HasValue)
            {
                string mandaiCode = matches.Columns.Contains("MandaiCode")
                    ? DbText(customer["MandaiCode"])
                    : null;
                lblMessage.CssClass = "error";
                lblMessage.Text = string.IsNullOrWhiteSpace(mandaiCode)
                    ? "This PTN does not map to an active market. Verify the source Mandai Code and market mapping."
                    : "Source Mandai Code " + System.Web.HttpUtility.HtmlEncode(mandaiCode) +
                      " does not match an active Market ID. This receipt is blocked until an administrator resolves the mapping.";
                return;
            }
            if (!Security.CanAccessMarket(mappedMarketId.Value))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "This PTN belongs to a market you are not authorized to access.";
                return;
            }
            var marketItem = ddlMarket.Items.FindByValue(
                mappedMarketId.Value.ToString(CultureInfo.InvariantCulture));
            if (marketItem == null)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "The PTN's active market is unavailable to this account.";
                return;
            }
            ddlMarket.SelectedValue = marketItem.Value;
            for (int i = 0; i < ddlType.Items.Count; i++)
            {
                if (string.Equals(ddlType.Items[i].Text, recordType,
                    StringComparison.OrdinalIgnoreCase))
                {
                    ddlType.SelectedIndex = i;
                    break;
                }
            }
            if (string.IsNullOrWhiteSpace(ddlType.SelectedValue))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "No active receipt type is configured for the detected " + recordType + " source.";
                return;
            }
            txtBaseAmount.ReadOnly = false;
            pnlFeri.Visible = false;
            pnlProperty.Visible = true;
            pnlCustomerIdentity.Visible = true;
            pnlGaleNumber.Visible = true;
            pnlCustomerBusinessType.Visible = true;
            SetPropertyFieldLabel(string.Equals(recordType, "Ota", StringComparison.OrdinalIgnoreCase)
                ? "OTA No."
                : "GALE No.");
            if (!string.IsNullOrWhiteSpace(recordType))
            {
                pnlRecordType.Visible = true;
                ltRecordType.Text = System.Web.HttpUtility.HtmlEncode(recordType);
                string sourceSheet = matches.Columns.Contains("SourceSheet")
                    ? DbText(customer["SourceSheet"])
                    : null;
                ltRecordSheet.Text = "";
                ViewState["CustomerSourceSheet"] = sourceSheet;
            }
            string mobile = DbText(customer["MobileNumber"]);
            int? customerId = DbInt(customer["CustomerId"]);
            int? propertyId = DbInt(customer["PropertyId"]);
            if (customerId.HasValue && string.IsNullOrWhiteSpace(mobile))
                customerId = null;

            txtCustomerPtn.Text = DbText(customer["PTNNumber"]) ?? "";
            txtGaleNumber.Text = DbText(customer["GaleNumber"]) ?? "";
            string propertyNumber = DbText(customer["PropertyNumber"]);
            if (string.IsNullOrWhiteSpace(propertyNumber))
            {
                string source = Convert.ToString(customer["SourceType"]);
                propertyNumber = source == "Ota"
                    ? DbText(customer["OtaNumber"])
                    : DbText(customer["GaleNumber"]);
            }
            var names = new System.Collections.Generic.List<string>();
            foreach (string column in new[] { "FirstNameMr", "MiddleNameMr", "LastNameMr" })
            {
                string value = DbText(customer[column]);
                if (!string.IsNullOrWhiteSpace(value)) names.Add(value);
            }
            txtCustomer.Text = names.Count > 0
                ? string.Join(" ", names)
                : DbText(customer["FullName"]) ?? "";
            txtMobile.Text = mobile ?? "";
            txtProperty.Text = propertyNumber ?? "";
            txtCustomerBusinessType.Text = DbText(customer["BusinessType"]) ?? "";
            bool isGale = string.Equals(recordType, "Gale", StringComparison.OrdinalIgnoreCase);
            DisplayGalePropertyInformation(
                isGale ? ReadGalePropertySnapshot(propertyId) : null,
                isGale && !propertyId.HasValue,
                Convert.ToString(ViewState["CustomerSourceSheet"]), propertyId);
            ViewState["Market2Rate"] = LoadMarket2Rate(
                txtCustomerPtn.Text,
                DbText(customer["SourceType"]),
                txtProperty.Text);
            Market2Rate market2Rate = ViewState["Market2Rate"] as Market2Rate;
            if (market2Rate != null && market2Rate.CurrentRent.HasValue &&
                market2Rate.CurrentRent.Value > 0m)
                txtBaseAmount.Text = market2Rate.CurrentRent.Value.ToString("0.00", CultureInfo.InvariantCulture);
            hfCustomerId.Value = customerId.HasValue ? customerId.Value.ToString(CultureInfo.InvariantCulture) : "";
            hfPropertyId.Value = propertyId.HasValue
                ? propertyId.Value.ToString(CultureInfo.InvariantCulture)
                : "";
            int? mappedCustomerId = DbInt(customer["CustomerId"]);
            LoadFinancialSummary(mappedMarketId.Value, mappedCustomerId, propertyId, txtCustomerPtn.Text);
            if (!customerId.HasValue)
                hfCustomerId.Value = "";
            UpdateBreakdownPreview();
            string rateConfigurationMessage = btnCreate.Enabled ? null : lblMessage.Text;

            var missingDetails = new List<string>();
            if (string.IsNullOrWhiteSpace(txtCustomer.Text))
                missingDetails.Add("Marathi name is not recorded; enter the name manually.");
            if (string.IsNullOrWhiteSpace(txtMobile.Text))
                missingDetails.Add("Mobile number is not mapped; enter it manually.");
            if (string.IsNullOrWhiteSpace(txtProperty.Text))
                missingDetails.Add("Source identification number is not mapped; verify and enter the existing number.");
            if (string.IsNullOrWhiteSpace(txtBaseAmount.Text))
                missingDetails.Add("Base/rent amount is not mapped; enter the approved amount.");
            if (!string.IsNullOrWhiteSpace(rateConfigurationMessage))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = (missingDetails.Count == 0
                    ? "Customer record found. "
                    : "Customer record found. " + string.Join(" ", missingDetails) + " ") +
                    rateConfigurationMessage;
            }
            else
            {
                lblMessage.CssClass = "success";
                lblMessage.Text = missingDetails.Count == 0
                    ? "Customer details loaded."
                    : "Customer record found. " + string.Join(" ", missingDetails);
            }
        }

        void ClearCustomerLookupDetails()
        {
            ViewState.Remove("Market2Rate");
            pnlRecordType.Visible = false;
            ltRecordType.Text = "";
            ViewState.Remove("CustomerSourceSheet");
            txtGaleNumber.Text = "";
            txtProperty.Text = "";
            txtMobile.Text = "";
            txtCustomer.Text = "";
            txtCustomerBusinessType.Text = "";
            txtBaseAmount.Text = "";
            ltBreakdown.Text = "";
            btnCreate.Enabled = true;
            hfCustomerId.Value = "";
            hfPropertyId.Value = "";
            DisplayGalePropertyInformation(null, false, null);
            hfPreviousOutstanding.Value = "0";
            SetFinancialSummary(new FinancialSummary(), 0m);
        }

        static GalePropertySnapshot ReadGalePropertySnapshot(SqlConnection connection,
            SqlTransaction transaction, int? propertyId)
        {
            if (!propertyId.HasValue)
                return null;

            using (var command = new SqlCommand(
                @"SELECT OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,OwnerMobileNumber,
                         GSTRegistered,GSTIN,RentType,RentAmount
                  FROM dbo.PropertyDetails
                  WHERE PropertyId=@PropertyId",
                connection, transaction))
            {
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId.Value;
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!reader.Read())
                        return null;
                    return ReadGalePropertySnapshot(reader);
                }
            }
        }

        static GalePropertySnapshot ReadGalePropertySnapshot(SqlDataReader reader)
        {
            return new GalePropertySnapshot
            {
                GaleNo = reader.IsDBNull(0) ? null : reader.GetString(0),
                GaleLocation = reader.IsDBNull(1) ? null : reader.GetString(1),
                GaleOwner = reader.IsDBNull(2) ? null : reader.GetString(2),
                OwnerAddress = reader.IsDBNull(3) ? null : reader.GetString(3),
                OwnerMobileNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                GSTRegistered = reader.IsDBNull(5) ? (bool?)null : reader.GetBoolean(5),
                GSTIN = reader.IsDBNull(6) ? null : reader.GetString(6),
                RentType = reader.IsDBNull(7) ? null : reader.GetString(7),
                RentAmount = reader.IsDBNull(8) ? (decimal?)null : reader.GetDecimal(8)
            };
        }

        static void AddGalePropertySnapshotParameters(SqlCommand command,
            GalePropertySnapshot property)
        {
            command.Parameters.Add("@GaleNoSnapshot", SqlDbType.NVarChar, 50).Value =
                property == null ? (object)DBNull.Value : (object)property.GaleNo ?? DBNull.Value;
            command.Parameters.Add("@GaleLocationSnapshot", SqlDbType.NVarChar, 200).Value =
                property == null ? (object)DBNull.Value : (object)property.GaleLocation ?? DBNull.Value;
            command.Parameters.Add("@GaleOwnerSnapshot", SqlDbType.NVarChar, 150).Value =
                property == null ? (object)DBNull.Value : (object)property.GaleOwner ?? DBNull.Value;
            command.Parameters.Add("@OwnerAddressSnapshot", SqlDbType.NVarChar, 500).Value =
                property == null ? (object)DBNull.Value : (object)property.OwnerAddress ?? DBNull.Value;
            command.Parameters.Add("@OwnerMobileNumberSnapshot", SqlDbType.VarChar, 10).Value =
                property == null ? (object)DBNull.Value : (object)property.OwnerMobileNumber ?? DBNull.Value;
            command.Parameters.Add("@GSTRegisteredSnapshot", SqlDbType.Bit).Value =
                property == null || !property.GSTRegistered.HasValue
                    ? (object)DBNull.Value : property.GSTRegistered.Value;
            command.Parameters.Add("@GSTINSnapshot", SqlDbType.VarChar, 15).Value =
                property == null ? (object)DBNull.Value : (object)property.GSTIN ?? DBNull.Value;
            command.Parameters.Add("@RentTypeSnapshot", SqlDbType.VarChar, 10).Value =
                property == null ? (object)DBNull.Value : (object)property.RentType ?? DBNull.Value;
            var rentAmount = command.Parameters.Add("@RentAmountSnapshot", SqlDbType.Decimal);
            rentAmount.Precision = 12;
            rentAmount.Scale = 2;
            rentAmount.Value = property == null || !property.RentAmount.HasValue
                ? (object)DBNull.Value : property.RentAmount.Value;
        }

        GalePropertySnapshot ReadGalePropertySnapshot(int? propertyId)
        {
            if (!propertyId.HasValue)
                return null;
            using (var connection = Database.OpenConnection())
                return ReadGalePropertySnapshot(connection, null, propertyId);
        }

        void DisplayGalePropertyInformation(GalePropertySnapshot property, bool unlinked,
            string sourceSheet, int? propertyId = null)
        {
            var html = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(sourceSheet))
                html.Append("<p class=\"muted\">Source worksheet: ")
                    .Append(System.Web.HttpUtility.HtmlEncode(sourceSheet))
                    .Append("</p>");

            if (property != null || unlinked)
            {
                html.Append("<section class=\"receipt-property-information\" aria-label=\"Gale / Property Information\">")
                    .Append("<h2>Gale / Property Information</h2>");
                if (unlinked)
                    html.Append("<p class=\"muted\">No Gale property record is linked to this PTN in the selected market.</p>");
                html.Append("<dl class=\"receipt-property-grid\">");
                AppendPropertyInformation(html, "Gale No", property == null ? null : property.GaleNo);
                AppendPropertyInformation(html, "Gale Location", property == null ? null : property.GaleLocation);
                AppendPropertyInformation(html, "Gale Owner", property == null ? null : property.GaleOwner);
                AppendPropertyInformation(html, "Mobile Number", property == null ? null : property.OwnerMobileNumber);
                AppendPropertyInformation(html, "Address", property == null ? null : property.OwnerAddress, "wide");
                AppendPropertyInformation(html, "GST Registered",
                    property == null || !property.GSTRegistered.HasValue
                        ? null
                        : property.GSTRegistered.Value ? "Yes" : "No");
                if (property != null && property.GSTRegistered == true)
                    AppendPropertyInformation(html, "GSTIN", property.GSTIN);
                AppendPropertyInformation(html, "Rent Type", property == null ? null : property.RentType);
                AppendPropertyInformation(html, "Rent Amount",
                    property != null && property.RentAmount.HasValue
                        ? "&#8377;" + FormatIndianAmount(property.RentAmount.Value)
                        : null,
                    null, true);
                if (propertyId.HasValue && Security.CanViewSensitivePropertyDetails())
                    AppendGaleOwnerRestrictedInformation(html, propertyId.Value);
                html.Append("</dl></section>");
            }
            ltRecordSheet.Text = html.ToString();
        }

        static void AppendGaleOwnerRestrictedInformation(StringBuilder html, int propertyId)
        {
            var details = Database.Table(
                @"SELECT BankAccountNumber,AccountHolderName,IFSCCode,Branch,
                         OwnerPermanentLocation
                  FROM dbo.PropertyDetails
                  WHERE PropertyId=@PropertyId",
                new SqlParameter("@PropertyId", propertyId));
            if (details.Rows.Count == 0)
                return;
            DataRow row = details.Rows[0];
            AppendPropertyInformation(html, "Bank Account Number", DbText(row["BankAccountNumber"]));
            AppendPropertyInformation(html, "Account Holder Name", DbText(row["AccountHolderName"]));
            AppendPropertyInformation(html, "IFSC Code", DbText(row["IFSCCode"]));
            AppendPropertyInformation(html, "Branch", DbText(row["Branch"]));
            AppendPropertyInformation(html, "Gale Owner Permanent Location",
                DbText(row["OwnerPermanentLocation"]), "wide");
        }

        static void AppendPropertyInformation(StringBuilder html, string label,
            string value, string cssClass = null, bool encodedMarkup = false)
        {
            html.Append("<div");
            if (!string.IsNullOrWhiteSpace(cssClass))
                html.Append(" class=\"").Append(cssClass).Append("\"");
            html.Append("><dt>").Append(System.Web.HttpUtility.HtmlEncode(label))
                .Append("</dt><dd>");
            if (string.IsNullOrWhiteSpace(value))
                html.Append("Not recorded");
            else if (encodedMarkup)
                html.Append(value);
            else
                html.Append(System.Web.HttpUtility.HtmlEncode(value.Trim()));
            html.Append("</dd></div>");
        }

        DataRow SelectCustomerLookupResult(DataTable matches)
        {
            if (matches.Rows.Count == 0)
                return null;

            var candidates = new List<DataRow>();
            foreach (DataRow row in matches.Rows)
                candidates.Add(row);

            var market2Candidates = new List<DataRow>();
            if (matches.Columns.Contains("IsMarket2"))
            {
                foreach (DataRow row in candidates)
                {
                    if (row["IsMarket2"] != DBNull.Value &&
                        Convert.ToBoolean(row["IsMarket2"]))
                        market2Candidates.Add(row);
                }
                if (market2Candidates.Count > 1)
                    return null;
                if (market2Candidates.Count == 1)
                {
                    DataRow market2 = market2Candidates[0];
                    if ((matches.Columns.Contains("PropertyMatchCount") &&
                         DbInt(market2["PropertyMatchCount"]) > 1) ||
                        (matches.Columns.Contains("IdentityMatchCount") &&
                         DbInt(market2["IdentityMatchCount"]) > 1))
                        return null;
                }
            }

            var sourceTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var customerIds = new HashSet<string>(StringComparer.Ordinal);
            var propertyIds = new HashSet<string>(StringComparer.Ordinal);
            var marketIds = new HashSet<string>(StringComparer.Ordinal);
            var identificationNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in candidates)
            {
                string sourceType = DbText(row["SourceType"]);
                if (!string.IsNullOrWhiteSpace(sourceType))
                    sourceTypes.Add(sourceType);
                string numberColumn = string.Equals(sourceType, "Ota", StringComparison.OrdinalIgnoreCase)
                    ? "OtaNumber"
                    : string.Equals(sourceType, "Gale", StringComparison.OrdinalIgnoreCase)
                        ? "GaleNumber"
                        : "";
                string identificationNumber = string.IsNullOrEmpty(numberColumn)
                    ? null
                    : DbText(row[numberColumn]);
                if (string.IsNullOrWhiteSpace(identificationNumber))
                    identificationNumber = DbText(row["PropertyNumber"]);
                if (!string.IsNullOrWhiteSpace(identificationNumber))
                    identificationNumbers.Add(identificationNumber);
                int? customerId = DbInt(row["CustomerId"]);
                int? propertyId = DbInt(row["PropertyId"]);
                if (customerId.HasValue)
                    customerIds.Add(customerId.Value.ToString(CultureInfo.InvariantCulture));
                if (propertyId.HasValue)
                    propertyIds.Add(propertyId.Value.ToString(CultureInfo.InvariantCulture));
                if (matches.Columns.Contains("MarketId"))
                {
                    int? marketId = DbInt(row["MarketId"]);
                    if (marketId.HasValue)
                        marketIds.Add(marketId.Value.ToString(CultureInfo.InvariantCulture));
                }
            }
            if (sourceTypes.Count > 1 || customerIds.Count > 1 || propertyIds.Count > 1 ||
                marketIds.Count > 1 || identificationNumbers.Count > 1)
                return null;
            if (market2Candidates.Count == 1)
                return market2Candidates[0];

            DataRow best = null;
            int bestScore = -1;
            foreach (DataRow row in candidates)
            {
                int score = 0;
                if (DbInt(row["CustomerId"]).HasValue) score += 4;
                if (DbInt(row["PropertyId"]).HasValue) score += 8;
                if (DbInt(row["CustomerMasterId"]) == 0) score += 2;
                if (matches.Columns.Contains("IsMarket2") &&
                    row["IsMarket2"] != DBNull.Value &&
                    Convert.ToBoolean(row["IsMarket2"])) score += 4;
                if (!string.IsNullOrWhiteSpace(DbText(row["MobileNumber"]))) score++;
                if (!string.IsNullOrWhiteSpace(DbText(row["BusinessType"]))) score++;
                if (!string.IsNullOrWhiteSpace(DbText(row["FirstNameMr"])) ||
                    !string.IsNullOrWhiteSpace(DbText(row["MiddleNameMr"])) ||
                    !string.IsNullOrWhiteSpace(DbText(row["LastNameMr"]))) score++;
                if (score > bestScore)
                {
                    best = row;
                    bestScore = score;
                }
            }
            return best;
        }

        DataTable SearchCustomers(string search, string searchType)
        {
            object marketId = DBNull.Value;
            int parsedMarketId;
            bool hasMarket = int.TryParse(ddlMarket.SelectedValue, out parsedMarketId);
            if (hasMarket)
                marketId = parsedMarketId;
            bool requirePropertyMatch = searchType != "PTN" && Security.IsMarketScopedRole();
            if (requirePropertyMatch &&
                (!hasMarket || !Security.CanAccessMarket(parsedMarketId)))
                return new DataTable();
            string like = "%" + search + "%";
            var results = Database.Table(
                @"SELECT gm.CustomerMasterId,
                         COALESCE(mi.CustomerId,pd.CustomerId) AS CustomerId,pd.PropertyId,
                         pd.MarketId,
                         gm.SourceType,gm.PTNNumber,
                         gale.IdentificationNumber AS GaleNumber,
                         COALESCE(NULLIF(gm.GaleOtaNumber,N''),ota.IdentificationNumber) AS OtaNumber,
                         gm.FirstNameMr,gm.MiddleNameMr,gm.LastNameMr,gm.BusinessType,
                         c.MobileNumber,c.FullName,
                         COALESCE(pd.OtaGaleNo,
                             CASE WHEN gm.SourceType='Ota' THEN gm.GaleOtaNumber ELSE gale.IdentificationNumber END) AS PropertyNumber
                  FROM dbo.GaleOtaCustomerMaster gm
                  LEFT JOIN dbo.Mandai mi
                    ON mi.PtnNumber=gm.PTNNumber AND mi.RecordType='CustomerIdentity' AND mi.IsActive=1
                  OUTER APPLY (
                    SELECT TOP 1 IdentificationNumber
                    FROM dbo.GaleOtaRecords
                    WHERE IdentityId=COALESCE(mi.LegacyIdentityId,mi.RecordId) AND RecordKind='Gale' AND IsActive=1
                    ORDER BY GaleOtaRecordId DESC
                  ) gale
                  OUTER APPLY (
                    SELECT TOP 1 IdentificationNumber
                    FROM dbo.GaleOtaRecords
                    WHERE IdentityId=COALESCE(mi.LegacyIdentityId,mi.RecordId) AND RecordKind='Ota' AND IsActive=1
                    ORDER BY GaleOtaRecordId DESC
                  ) ota
                  LEFT JOIN dbo.PropertyDetails pd
                    ON @MarketId IS NOT NULL AND pd.MarketId=@MarketId
                   AND ((gm.SourceType='Ota' AND pd.OtaGaleNo=COALESCE(NULLIF(gm.GaleOtaNumber,N''),ota.IdentificationNumber))
                        OR (mi.CustomerId IS NOT NULL AND pd.CustomerId=mi.CustomerId))
                  LEFT JOIN dbo.Customers c ON c.CustomerId=COALESCE(mi.CustomerId,pd.CustomerId)
                  WHERE gm.IsActive=1 AND
                   ((@SearchType='PTN' AND gm.PTNNumber=@Search)
                     OR (@SearchType='Gale' AND gm.SourceType='Gale'
                         AND COALESCE(NULLIF(gm.GaleOtaNumber,N''),gale.IdentificationNumber)=@Search)
                     OR (@SearchType='Ota' AND gm.SourceType='Ota'
                         AND COALESCE(NULLIF(gm.GaleOtaNumber,N''),ota.IdentificationNumber)=@Search)
                     OR (@SearchType='Mobile' AND c.MobileNumber=@Search)
                     OR (@SearchType='Name' AND
                         (gm.FirstNameMr LIKE @Like OR gm.MiddleNameMr LIKE @Like OR gm.LastNameMr LIKE @Like
                         OR c.FullName LIKE @Like)))
                   AND (@RequirePropertyMatch=0 OR pd.PropertyId IS NOT NULL)
                  ORDER BY gm.CustomerMasterId",
                CustomerSearchParameters(search, like, searchType, marketId, requirePropertyMatch));

            if (searchType == "PTN" || searchType == "Gale" || searchType == "Ota")
            {
                results.Merge(Database.Table(
                    @"SELECT CAST(0 AS INT) AS CustomerMasterId,
                             COALESCE(i.CustomerId,pd.CustomerId) AS CustomerId,pd.PropertyId,
                             pd.MarketId,
                             CASE WHEN gale.IdentificationNumber IS NOT NULL AND ota.IdentificationNumber IS NOT NULL
                                  THEN 'Ambiguous'
                                  WHEN gale.IdentificationNumber IS NOT NULL THEN 'Gale'
                                  WHEN ota.IdentificationNumber IS NOT NULL THEN 'Ota' ELSE '' END AS SourceType,
                             i.PtnNumber AS PTNNumber,gale.IdentificationNumber AS GaleNumber,
                             ota.IdentificationNumber AS OtaNumber,
                             i.FirstNameMarathi AS FirstNameMr,i.MiddleNameMarathi AS MiddleNameMr,
                             i.LastNameMarathi AS LastNameMr,i.BusinessType,c.MobileNumber,c.FullName,
                             COALESCE(pd.OtaGaleNo,ota.IdentificationNumber,gale.IdentificationNumber) AS PropertyNumber
                      FROM dbo.Mandai i
                      LEFT JOIN dbo.Customers c ON c.CustomerId=i.CustomerId
                      OUTER APPLY (
                        SELECT TOP 1 IdentificationNumber
                        FROM dbo.GaleOtaRecords
                        WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId) AND RecordKind='Gale' AND IsActive=1
                        ORDER BY GaleOtaRecordId DESC
                      ) gale
                      OUTER APPLY (
                        SELECT TOP 1 IdentificationNumber
                        FROM dbo.GaleOtaRecords
                        WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId) AND RecordKind='Ota' AND IsActive=1
                        ORDER BY GaleOtaRecordId DESC
                      ) ota
                      LEFT JOIN dbo.PropertyDetails pd
                        ON @MarketId IS NOT NULL AND pd.MarketId=@MarketId
                       AND ((i.CustomerId IS NOT NULL AND pd.CustomerId=i.CustomerId)
                            OR pd.OtaGaleNo=ota.IdentificationNumber
                            OR pd.OtaGaleNo=gale.IdentificationNumber)
                      WHERE i.RecordType='CustomerIdentity' AND i.IsActive=1 AND
                        ((@SearchType='PTN' AND i.PtnNumber=@Search)
                         OR (@SearchType='Gale' AND gale.IdentificationNumber=@Search)
                         OR (@SearchType='Ota' AND ota.IdentificationNumber=@Search))
                        AND (@RequirePropertyMatch=0 OR pd.PropertyId IS NOT NULL)
                      ORDER BY i.RecordId",
                    CustomerSearchParameters(search, like, searchType, marketId, requirePropertyMatch)), true, MissingSchemaAction.Add);
            }

            if (searchType == "Mobile" || searchType == "Name")
            {
                results.Merge(Database.Table(
                    @"SELECT TOP 20 CAST(0 AS INT) AS CustomerMasterId,c.CustomerId,pd.PropertyId,
                             pd.MarketId,
                             CASE WHEN gale.IdentificationNumber IS NOT NULL AND ota.IdentificationNumber IS NOT NULL
                                  THEN 'Ambiguous'
                                  WHEN gale.IdentificationNumber IS NOT NULL THEN 'Gale'
                                  WHEN ota.IdentificationNumber IS NOT NULL THEN 'Ota' ELSE '' END AS SourceType,
                             i.PtnNumber AS PTNNumber,gale.IdentificationNumber AS GaleNumber,
                             ota.IdentificationNumber AS OtaNumber,
                             i.FirstNameMarathi AS FirstNameMr,i.MiddleNameMarathi AS MiddleNameMr,
                             i.LastNameMarathi AS LastNameMr,i.BusinessType,c.MobileNumber,c.FullName,pd.OtaGaleNo AS PropertyNumber
                      FROM dbo.Customers c
                      LEFT JOIN dbo.Mandai i ON i.CustomerId=c.CustomerId
                         AND i.RecordType='CustomerIdentity' AND i.IsActive=1
                      LEFT JOIN dbo.PropertyDetails pd
                        ON @MarketId IS NOT NULL AND pd.CustomerId=c.CustomerId AND pd.MarketId=@MarketId
                      OUTER APPLY (
                        SELECT TOP 1 IdentificationNumber
                        FROM dbo.GaleOtaRecords
                        WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId) AND RecordKind='Gale' AND IsActive=1
                        ORDER BY GaleOtaRecordId DESC
                      ) gale
                      OUTER APPLY (
                        SELECT TOP 1 IdentificationNumber
                        FROM dbo.GaleOtaRecords
                        WHERE IdentityId=COALESCE(i.LegacyIdentityId,i.RecordId) AND RecordKind='Ota' AND IsActive=1
                        ORDER BY GaleOtaRecordId DESC
                      ) ota
                      WHERE ((@SearchType='Mobile' AND c.MobileNumber=@Search)
                         OR (@SearchType='Name' AND c.FullName LIKE @Like))
                        AND (@RequirePropertyMatch=0 OR pd.PropertyId IS NOT NULL)
                      ORDER BY c.CustomerId,pd.PropertyId",
                    CustomerSearchParameters(search, like, searchType, marketId, requirePropertyMatch)), true, MissingSchemaAction.Add);
            }

            if (searchType == "PTN")
            {
                results.Merge(Database.Table(
                    @";WITH LatestMarket2Batch AS
                      (
                          SELECT TOP 1 h.BatchId
                          FROM dbo.MasterImportHistory h
                          INNER JOIN dbo.ExcelImportBatch b
                            ON b.BatchId=h.BatchId AND b.Status='Imported'
                          WHERE h.MasterType='Market2' AND h.Status='Committed'
                          ORDER BY h.ImportId DESC
                      ),
                      Market2Rows AS
                      (
                          SELECT s.WorksheetName AS SourceSheet,s.WorksheetRow AS SourceExcelRow,
                                 JSON_VALUE(s.RecordJson,'$.RecordKind') AS SourceType,
                                 NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.MandaiCode'))),'') AS MandaiCode,
                                 NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.PTNNumber'))),'') AS PTNNumber,
                                 NULLIF(LTRIM(RTRIM(JSON_VALUE(s.RecordJson,'$.GalaOteNumber'))),'') AS GalaOteNumber,
                                 NULLIF(JSON_VALUE(s.RecordJson,'$.FirstNameMr'),'') AS FirstNameMr,
                                 NULLIF(JSON_VALUE(s.RecordJson,'$.MiddleNameMr'),'') AS MiddleNameMr,
                                 NULLIF(JSON_VALUE(s.RecordJson,'$.LastNameMr'),'') AS LastNameMr,
                                 NULLIF(JSON_VALUE(s.RecordJson,'$.BusinessType'),'') AS BusinessType
                          FROM dbo.ExcelImportStaging s
                          INNER JOIN LatestMarket2Batch b ON b.BatchId=s.BatchId
                          WHERE s.IsValid=1 AND s.IsImported=1
                            AND JSON_VALUE(s.RecordJson,'$.RecordKind') IN ('Ota','Gale')
                      )
                      SELECT CAST(0 AS INT) AS CustomerMasterId,
                             CASE
                                 WHEN mapping.HasConflict=1 THEN CAST(NULL AS INT)
                                 WHEN property.MatchCount=1 AND property.CustomerId IS NOT NULL
                                     THEN property.CustomerId
                                 WHEN identityMatch.MatchCount=1 THEN identityMatch.CustomerId
                                 ELSE CAST(NULL AS INT)
                             END AS CustomerId,
                             CASE WHEN mapping.HasConflict=0 AND property.MatchCount=1
                                  THEN property.PropertyId ELSE CAST(NULL AS INT) END AS PropertyId,
                             property.MatchCount AS PropertyMatchCount,
                             identityMatch.MatchCount AS IdentityMatchCount,
                             r.SourceType,r.SourceSheet,r.SourceExcelRow,r.MandaiCode,
                             sourceMarket.MarketId,r.PTNNumber,
                             CASE WHEN r.SourceType='Gale'
                                  THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber) END AS GaleNumber,
                             CASE WHEN r.SourceType='Ota'
                                  THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber) END AS OtaNumber,
                             COALESCE(r.FirstNameMr,master.FirstNameMr) AS FirstNameMr,
                             COALESCE(r.MiddleNameMr,master.MiddleNameMr) AS MiddleNameMr,
                             COALESCE(r.LastNameMr,master.LastNameMr) AS LastNameMr,
                             COALESCE(r.BusinessType,master.BusinessType) AS BusinessType,
                             c.MobileNumber,c.FullName,
                             CASE WHEN r.SourceType='Ota'
                                  THEN COALESCE(property.OtaGaleNo,r.GalaOteNumber,master.GaleOtaNumber)
                                  WHEN r.SourceType='Gale' THEN COALESCE(r.GalaOteNumber,master.GaleOtaNumber)
                                  ELSE NULL END AS PropertyNumber,
                             CAST(1 AS BIT) AS IsMarket2
                      FROM Market2Rows r
                      LEFT JOIN dbo.Markets sourceMarket
                        ON sourceMarket.MarketId=TRY_CONVERT(INT,r.MandaiCode)
                       AND sourceMarket.IsActive=1
                      OUTER APPLY
                      (
                          SELECT TOP 1 gm.GaleOtaNumber,gm.FirstNameMr,gm.MiddleNameMr,
                                       gm.LastNameMr,gm.BusinessType
                          FROM dbo.GaleOtaCustomerMaster gm
                          WHERE gm.IsActive=1 AND gm.SourceType=r.SourceType
                            AND ((r.SourceType='Gale' AND gm.PTNNumber=r.PTNNumber)
                                 OR (r.SourceType='Ota' AND gm.PTNNumber=r.PTNNumber
                                     AND NULLIF(gm.GaleOtaNumber,N'')=r.GalaOteNumber))
                          ORDER BY gm.CustomerMasterId DESC
                      ) master
                      OUTER APPLY
                      (
                          SELECT COUNT(*) AS MatchCount,MIN(i.CustomerId) AS CustomerId
                          FROM dbo.Mandai i
                          WHERE i.RecordType='CustomerIdentity' AND i.IsActive=1
                            AND i.PtnNumber=r.PTNNumber
                      ) identityMatch
                      OUTER APPLY
                      (
                          SELECT COUNT(*) AS MatchCount,MIN(pd.PropertyId) AS PropertyId,
                                 MIN(pd.CustomerId) AS CustomerId,MIN(pd.OtaGaleNo) AS OtaGaleNo
                          FROM dbo.PropertyDetails pd
                          WHERE sourceMarket.MarketId IS NOT NULL
                            AND pd.MarketId=sourceMarket.MarketId
                            AND (
                                 (r.SourceType='Ota' AND NULLIF(r.GalaOteNumber,N'') IS NOT NULL
                                  AND pd.OtaGaleNo=r.GalaOteNumber)
                                 OR (r.SourceType='Gale'
                                     AND COALESCE(NULLIF(r.GalaOteNumber,N''),NULLIF(master.GaleOtaNumber,N'')) IS NOT NULL
                                     AND pd.OtaGaleNo=COALESCE(NULLIF(r.GalaOteNumber,N''),master.GaleOtaNumber))
                                 OR (identityMatch.MatchCount=1
                                     AND pd.CustomerId=identityMatch.CustomerId
                                     AND ((r.SourceType='Ota' AND NULLIF(r.GalaOteNumber,N'') IS NULL)
                                          OR (r.SourceType='Gale'
                                              AND NULLIF(r.GalaOteNumber,N'') IS NULL
                                              AND NULLIF(master.GaleOtaNumber,N'') IS NULL)
                                          ))
                            )
                      ) property
                      CROSS APPLY
                      (
                          SELECT CONVERT(BIT,CASE
                              WHEN identityMatch.MatchCount=1 AND property.MatchCount=1
                               AND identityMatch.CustomerId IS NOT NULL
                               AND property.CustomerId IS NOT NULL
                               AND identityMatch.CustomerId<>property.CustomerId
                              THEN 1 ELSE 0 END) AS HasConflict
                      ) mapping
                      LEFT JOIN dbo.Customers c
                        ON c.CustomerId=CASE
                            WHEN mapping.HasConflict=1 THEN CAST(NULL AS INT)
                            WHEN property.MatchCount=1 AND property.CustomerId IS NOT NULL
                                THEN property.CustomerId
                            WHEN identityMatch.MatchCount=1 THEN identityMatch.CustomerId
                            ELSE CAST(NULL AS INT)
                        END
                      WHERE r.PTNNumber=@Search
                        AND (@RequirePropertyMatch=0 OR
                             (property.MatchCount=1 AND property.CustomerId IS NOT NULL
                              AND mapping.HasConflict=0))
                      ORDER BY r.SourceType,r.SourceExcelRow",
                    CustomerSearchParameters(search, like, searchType, marketId, requirePropertyMatch)),
                    true, MissingSchemaAction.Add);
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = results.Rows.Count - 1; i >= 0; i--)
            {
                DataRow row = results.Rows[i];
                string sourceRow = results.Columns.Contains("SourceSheet") &&
                    results.Columns.Contains("SourceExcelRow")
                    ? Convert.ToString(row["SourceSheet"]) + "|" +
                        Convert.ToString(row["SourceExcelRow"])
                    : "";
                string key = string.Join("|", new[]
                {
                    Convert.ToString(row["CustomerId"]),
                    Convert.ToString(row["PropertyId"]),
                    Convert.ToString(row["SourceType"]),
                    Convert.ToString(row["PTNNumber"]),
                    Convert.ToString(row["GaleNumber"]),
                    Convert.ToString(row["OtaNumber"]),
                    sourceRow,
                    Convert.ToString(row["CustomerMasterId"])
                });
                if (!seen.Add(key))
                    results.Rows.RemoveAt(i);
            }
            return results;
        }

        static SqlParameter[] CustomerSearchParameters(string search, string like,
            string searchType, object marketId, bool requirePropertyMatch)
        {
            return new[]
            {
                new SqlParameter("@Search", SqlDbType.NVarChar, 150) { Value = search },
                new SqlParameter("@Like", SqlDbType.NVarChar, 302) { Value = like },
                new SqlParameter("@SearchType", SqlDbType.VarChar, 10) { Value = searchType },
                new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId },
                new SqlParameter("@RequirePropertyMatch", SqlDbType.Bit) { Value = requirePropertyMatch }
            };
        }

        void LoadFinancialSummary(int marketId, int? customerId, int? propertyId, string ptnNumber)
        {
            var summary = ReadFinancialSummary(marketId, customerId, propertyId, ptnNumber);
            SetFinancialSummary(summary, CurrentAmountFromDisplay());
            hfCustomerId.Value = customerId.HasValue
                ? customerId.Value.ToString(CultureInfo.InvariantCulture) : "";
            hfPropertyId.Value = propertyId.HasValue
                ? propertyId.Value.ToString(CultureInfo.InvariantCulture) : "";
        }

        void RefreshCustomerFinancialSummary()
        {
            int marketId;
            if (!int.TryParse(ddlMarket.SelectedValue, out marketId))
            {
                hfPropertyId.Value = "";
                SetFinancialSummary(new FinancialSummary(), CurrentAmountFromDisplay());
                return;
            }
            int? customerId = null;
            int? propertyId = null;
            string error;
            if (!string.IsNullOrWhiteSpace(txtMobile.Text) &&
                !string.IsNullOrWhiteSpace(txtProperty.Text))
                TryResolveExistingTarget(marketId, txtMobile.Text.Trim(),
                    txtProperty.Text.Trim(), false, out customerId, out propertyId, out error);
            LoadFinancialSummary(marketId, customerId, propertyId, txtCustomerPtn.Text.Trim());
        }

        FinancialSummary ReadFinancialSummary(int marketId, int? customerId,
            int? propertyId, string ptnNumber)
        {
            var row = Database.Table(FinancialSummarySql,
                new SqlParameter("@MarketId", marketId),
                new SqlParameter("@CustomerId", SqlDbType.Int)
                {
                    Value = customerId.HasValue ? (object)customerId.Value : DBNull.Value
                },
                new SqlParameter("@PropertyId", SqlDbType.Int)
                {
                    Value = propertyId.HasValue ? (object)propertyId.Value : DBNull.Value
                },
                new SqlParameter("@PTNNumber", SqlDbType.NVarChar, 30)
                {
                    Value = string.IsNullOrWhiteSpace(ptnNumber)
                        ? (object)DBNull.Value : ptnNumber.Trim()
                }).Rows[0];
            return ReadFinancialSummary(row);
        }

        static FinancialSummary ReadFinancialSummary(SqlConnection connection,
            SqlTransaction transaction, int marketId, int customerId,
            int propertyId, string ptnNumber)
        {
            using (var command = new SqlCommand(FinancialSummarySql, connection, transaction))
            {
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                command.Parameters.Add("@PTNNumber", SqlDbType.NVarChar, 30).Value =
                    string.IsNullOrWhiteSpace(ptnNumber) ? (object)DBNull.Value : ptnNumber.Trim();
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!reader.Read())
                        return new FinancialSummary();
                    return new FinancialSummary
                    {
                        PreviousAmount = reader.GetDecimal(0),
                        PreviousAmountPaid = reader.GetDecimal(1),
                        PreviousOutstandingAmount = reader.GetDecimal(2)
                    };
                }
            }
        }

        static readonly string FinancialSummarySql =
            @";WITH PriorReceipts AS
              (
                  SELECT r.ReceiptId,r.TotalAmount,r.PaymentMode,r.Status,r.CurrentAmount,r.AmountReceived,
                         transactionPayments.Amount AS TransactionPaymentAmount,
                         gatewayPayments.Amount AS GatewayPaymentAmount
                  FROM dbo.New_Receipts r
                  OUTER APPLY
                  (
                      SELECT SUM(CASE WHEN pt.Status='Reversal' THEN -pt.Amount ELSE pt.Amount END) AS Amount
                      FROM dbo.Payment pt
                      WHERE pt.ReceiptId=r.ReceiptId AND pt.RecordType='PaymentTransaction'
                        AND pt.Status IN ('Success','Reversal')
                  ) transactionPayments
                  OUTER APPLY
                  (
                      SELECT SUM(p.Amount) AS Amount
                      FROM dbo.Payment p
                      WHERE p.ReceiptId=r.ReceiptId AND p.RecordType='Payment' AND p.Status='Success'
                  ) gatewayPayments
                  WHERE r.MarketId=@MarketId
                    AND ((@CustomerId IS NOT NULL AND @PropertyId IS NOT NULL
                          AND r.CustomerId=@CustomerId AND r.PropertyId=@PropertyId)
                         OR (@PTNNumber IS NOT NULL AND r.PTNNumber=@PTNNumber))
                    AND r.Status='Paid' AND r.IsDeleted=0 AND r.DeletedAt IS NULL
              )
              SELECT COALESCE(SUM(CASE WHEN CurrentAmount IS NULL THEN TotalAmount ELSE CurrentAmount END),0) AS PreviousAmount,
                     COALESCE(SUM(CASE WHEN AmountReceived IS NOT NULL THEN AmountReceived
                                       WHEN TransactionPaymentAmount IS NOT NULL THEN TransactionPaymentAmount
                                       WHEN GatewayPaymentAmount IS NOT NULL THEN GatewayPaymentAmount
                                       WHEN Status='Paid' THEN TotalAmount ELSE 0 END),0) AS PreviousAmountPaid,
                     CASE WHEN
                         COALESCE(SUM(CASE WHEN CurrentAmount IS NULL THEN TotalAmount ELSE CurrentAmount END),0)
                         >
                         COALESCE(SUM(CASE WHEN AmountReceived IS NOT NULL THEN AmountReceived
                                           WHEN TransactionPaymentAmount IS NOT NULL THEN TransactionPaymentAmount
                                           WHEN GatewayPaymentAmount IS NOT NULL THEN GatewayPaymentAmount
                                           WHEN Status='Paid' THEN TotalAmount ELSE 0 END),0)
                     THEN
                         COALESCE(SUM(CASE WHEN CurrentAmount IS NULL THEN TotalAmount ELSE CurrentAmount END),0)
                         -
                         COALESCE(SUM(CASE WHEN AmountReceived IS NOT NULL THEN AmountReceived
                                           WHEN TransactionPaymentAmount IS NOT NULL THEN TransactionPaymentAmount
                                           WHEN GatewayPaymentAmount IS NOT NULL THEN GatewayPaymentAmount
                                           WHEN Status='Paid' THEN TotalAmount ELSE 0 END),0)
                     ELSE 0 END AS PreviousOutstandingAmount
              FROM PriorReceipts";

        static FinancialSummary ReadFinancialSummary(DataRow row)
        {
            return new FinancialSummary
            {
                PreviousAmount = Convert.ToDecimal(row["PreviousAmount"]),
                PreviousAmountPaid = Convert.ToDecimal(row["PreviousAmountPaid"]),
                PreviousOutstandingAmount = Convert.ToDecimal(row["PreviousOutstandingAmount"])
            };
        }

        protected string RenderPreviousPaymentHistory()
        {
            int marketId;
            if (!int.TryParse(ddlMarket.SelectedValue, out marketId) ||
                !Security.CanAccessMarket(marketId))
                return "<p class=\"receipt-history-empty\">Search a PTN and property to view previous payments.</p>";

            int? customerId = null;
            int? propertyId = null;
            string error;
            if (!string.IsNullOrWhiteSpace(txtMobile.Text) &&
                !string.IsNullOrWhiteSpace(txtProperty.Text))
                TryResolveExistingTarget(marketId, txtMobile.Text.Trim(),
                    txtProperty.Text.Trim(), false, out customerId, out propertyId, out error);
            string ptnNumber = string.IsNullOrWhiteSpace(txtCustomerPtn.Text)
                ? null : txtCustomerPtn.Text.Trim();
            if ((!customerId.HasValue || !propertyId.HasValue) &&
                string.IsNullOrWhiteSpace(ptnNumber))
                return "<p class=\"receipt-history-empty\">Search a PTN to view previous payments.</p>";

            var history = Database.Table(
                @"SELECT r.ReceiptNumber,r.IssueDate,r.PaymentMode,
                         COALESCE(r.AmountReceived,transactionPayments.Amount,gatewayPayments.Amount,
                                  CASE WHEN r.Status='Paid' THEN r.TotalAmount ELSE 0 END) AS AmountReceived,
                         COALESCE(r.RemainingPendingAmount,0) AS RemainingPendingAmount
                  FROM dbo.New_Receipts r
                  OUTER APPLY
                  (
                      SELECT SUM(CASE WHEN pt.Status='Reversal' THEN -pt.Amount ELSE pt.Amount END) AS Amount
                      FROM dbo.Payment pt
                      WHERE pt.ReceiptId=r.ReceiptId AND pt.RecordType='PaymentTransaction'
                        AND pt.Status IN ('Success','Reversal')
                  ) transactionPayments
                  OUTER APPLY
                  (
                      SELECT SUM(p.Amount) AS Amount
                      FROM dbo.Payment p
                      WHERE p.ReceiptId=r.ReceiptId AND p.RecordType='Payment' AND p.Status='Success'
                  ) gatewayPayments
                  WHERE r.MarketId=@MarketId
                    AND ((@CustomerId IS NOT NULL AND @PropertyId IS NOT NULL
                          AND r.CustomerId=@CustomerId AND r.PropertyId=@PropertyId)
                         OR (@PTNNumber IS NOT NULL AND r.PTNNumber=@PTNNumber))
                    AND r.Status='Paid' AND r.IsDeleted=0 AND r.DeletedAt IS NULL
                  ORDER BY r.IssueDate DESC,r.ReceiptId DESC",
                new SqlParameter("@MarketId", marketId),
                new SqlParameter("@CustomerId", SqlDbType.Int)
                {
                    Value = customerId.HasValue ? (object)customerId.Value : DBNull.Value
                },
                new SqlParameter("@PropertyId", SqlDbType.Int)
                {
                    Value = propertyId.HasValue ? (object)propertyId.Value : DBNull.Value
                },
                new SqlParameter("@PTNNumber", SqlDbType.NVarChar, 30)
                {
                    Value = ptnNumber == null ? (object)DBNull.Value : ptnNumber
                });
            if (history.Rows.Count == 0)
                return "<p class=\"receipt-history-empty\">No previous payment transactions for this customer and property.</p>";

            var html = new StringBuilder();
            html.Append("<div class=\"table-wrap\"><table class=\"receipt-history-table\"><thead><tr>")
                .Append("<th scope=\"col\">Receipt</th><th scope=\"col\">Payment Date</th>")
                .Append("<th scope=\"col\">Payment Mode</th><th scope=\"col\">Amount Received</th>")
                .Append("<th scope=\"col\">Remaining Balance</th></tr></thead><tbody>");
            foreach (DataRow row in history.Rows)
            {
                string receiptNumber = System.Web.HttpUtility.HtmlEncode(Convert.ToString(row["ReceiptNumber"]));
                string paymentMode = Convert.ToString(row["PaymentMode"]);
                if (string.IsNullOrWhiteSpace(paymentMode))
                    paymentMode = "Not recorded";
                paymentMode = System.Web.HttpUtility.HtmlEncode(paymentMode);
                string paymentDate = row["IssueDate"] == DBNull.Value
                    ? "Not recorded"
                    : Convert.ToDateTime(row["IssueDate"]).ToString("dd MMM yyyy, HH:mm", CultureInfo.GetCultureInfo("en-IN"));
                decimal amountReceived = Convert.ToDecimal(row["AmountReceived"]);
                decimal remainingBalance = Convert.ToDecimal(row["RemainingPendingAmount"]);
                html.Append("<tr><td data-label=\"Receipt\">").Append(receiptNumber)
                    .Append("</td><td data-label=\"Payment Date\">").Append(System.Web.HttpUtility.HtmlEncode(paymentDate))
                    .Append("</td><td data-label=\"Payment Mode\">").Append(paymentMode)
                    .Append("</td><td data-label=\"Amount Received\" class=\"receipt-history-money\">&#8377;")
                    .Append(FormatIndianAmount(amountReceived))
                    .Append("</td><td data-label=\"Remaining Balance\" class=\"receipt-history-money\">&#8377;")
                    .Append(FormatIndianAmount(remainingBalance)).Append("</td></tr>");
            }
            return html.Append("</tbody></table></div>").ToString();
        }

        static string FormatIndianAmount(decimal amount)
        {
            return amount.ToString("N2", CultureInfo.GetCultureInfo("en-IN"));
        }

        static bool TryParseBaseAmount(string value, out decimal amount)
        {
            return decimal.TryParse(value, NumberStyles.Number,
                CultureInfo.GetCultureInfo("en-IN"), out amount);
        }

        void SetFinancialSummary(FinancialSummary summary, decimal currentAmount)
        {
            ltPreviousAmount.Text = FormatIndianAmount(summary.PreviousAmount);
            ltPreviousAmountPaid.Text = FormatIndianAmount(summary.PreviousAmountPaid);
            ltPreviousOutstanding.Text = FormatIndianAmount(summary.PreviousOutstandingAmount);
            hfPreviousOutstanding.Value = summary.PreviousOutstandingAmount.ToString("0.00", CultureInfo.InvariantCulture);
            UpdateFinancialSummaryCurrentAmount(currentAmount);
        }

        void UpdateFinancialSummaryCurrentAmount(decimal currentAmount)
        {
            decimal previousOutstanding;
            if (!decimal.TryParse(hfPreviousOutstanding.Value, NumberStyles.Number,
                CultureInfo.InvariantCulture, out previousOutstanding))
                previousOutstanding = 0m;
            ltCurrentAmount.Text = FormatIndianAmount(currentAmount);
            ltTotalPayable.Text = FormatIndianAmount(previousOutstanding + currentAmount);
        }

        decimal CurrentAmountFromDisplay()
        {
            decimal amount;
            return decimal.TryParse(ltCurrentAmount.Text, NumberStyles.Number,
                CultureInfo.GetCultureInfo("en-IN"), out amount) ? amount : 0m;
        }

        bool TryResolveExistingTarget(int marketId, string mobile, string propertyNumber,
            bool isPheriParvana, out int? customerId, out int? propertyId, out string error)
        {
            customerId = null;
            propertyId = null;
            error = null;
            if (isPheriParvana)
                return true;

            int selectedCustomerId;
            if (int.TryParse(hfCustomerId.Value, out selectedCustomerId))
            {
                var selectedCustomer = Database.Table(
                    "SELECT CustomerId FROM dbo.Customers WHERE CustomerId=@CustomerId AND MobileNumber=@Mobile",
                    new SqlParameter("@CustomerId", selectedCustomerId),
                    new SqlParameter("@Mobile", mobile));
                if (selectedCustomer.Rows.Count != 1)
                {
                    error = "The selected customer no longer matches this mobile number. Search and select the customer again.";
                    return false;
                }
                customerId = selectedCustomerId;
            }
            else
            {
                var customers = Database.Table(
                    "SELECT TOP 2 CustomerId FROM dbo.Customers WHERE MobileNumber=@Mobile ORDER BY CustomerId",
                    new SqlParameter("@Mobile", mobile));
                if (customers.Rows.Count > 1)
                {
                    error = "Several customers share this mobile number. Search by mobile and select the correct customer.";
                    return false;
                }
                if (customers.Rows.Count == 1)
                    customerId = Convert.ToInt32(customers.Rows[0]["CustomerId"]);
            }

            int selectedPropertyId;
            if (int.TryParse(hfPropertyId.Value, out selectedPropertyId))
            {
                var selectedProperty = Database.Table(
                    @"SELECT PropertyId FROM dbo.PropertyDetails
                      WHERE PropertyId=@PropertyId AND MarketId=@MarketId AND OtaGaleNo=@Property",
                    new SqlParameter("@PropertyId", selectedPropertyId),
                    new SqlParameter("@MarketId", marketId),
                    new SqlParameter("@Property", propertyNumber));
                if (selectedProperty.Rows.Count != 1)
                {
                    error = "The selected property no longer matches this market and identification number. Search again.";
                    return false;
                }
                propertyId = selectedPropertyId;
            }
            else
            {
                var properties = Database.Table(
                    @"SELECT TOP 2 PropertyId FROM dbo.PropertyDetails
                      WHERE MarketId=@MarketId AND OtaGaleNo=@Property
                      ORDER BY PropertyId",
                    new SqlParameter("@MarketId", marketId),
                    new SqlParameter("@Property", propertyNumber));
                if (properties.Rows.Count > 1)
                {
                    error = "Several properties share this identification number. Search by customer name or mobile and select the correct property.";
                    return false;
                }
                if (properties.Rows.Count == 1)
                    propertyId = Convert.ToInt32(properties.Rows[0]["PropertyId"]);
            }
            return true;
        }

        static string DbText(object value)
        {
            return value == null || value == DBNull.Value
                ? null
                : Convert.ToString(value).Trim();
        }

        static int? DbInt(object value)
        {
            return value == null || value == DBNull.Value
                ? (int?)null
                : Convert.ToInt32(value);
        }

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!RequireReceiptCreationPermission())
                return;
            lblMessage.Text = "";
            string idempotencyKey = CurrentIdempotencyKey();
            if (TryShowExistingReceipt(idempotencyKey))
                return;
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
            if (!Security.CanAccessMarket(marketId))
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
            string createPermission = Security.IsPheriParvanaType(typeName)
                ? "PheriParvana.Create" : "Receipt.Create";
            if (!Security.HasPermission(createPermission))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "You are not authorized to create this receipt type.";
                return;
            }
            if (!ValidateConfiguredRequiredFields())
                return;
            bool isPheriParvana = Security.IsPheriParvanaType(key);
            bool isHawker = key == "hawker";
            if (isHawker)
            {
                if (tr["FixedBaseAmount"] == DBNull.Value ||
                    Convert.ToDecimal(tr["FixedBaseAmount"]) <= 0m)
                { lblMessage.Text = "The Hawker amount has not been configured."; return; }
                baseAmount = Convert.ToDecimal(tr["FixedBaseAmount"]);
            }
            else if (!TryParseBaseAmount(txtBaseAmount.Text, out baseAmount) ||
                baseAmount <= 0 || decimal.Round(baseAmount, 2) != baseAmount)
            { lblMessage.Text = "Enter a valid base amount with no more than two decimal places."; return; }
            var digits = "";
            foreach (char c in txtMobile.Text ?? "") if (char.IsDigit(c)) digits += c;
            if (digits.Length != 10) { lblMessage.Text = "Customer Mobile Number must be 10 digits."; return; }
            if (string.IsNullOrWhiteSpace(txtCustomer.Text)) { lblMessage.Text = "Customer name is required."; return; }
            if (string.IsNullOrWhiteSpace(txtProperty.Text) && !isPheriParvana)
            { lblMessage.Text = "Enter " + GetPropertyFieldLabel(); return; }
            if ((key == "ota" || key == "gale") &&
                string.IsNullOrWhiteSpace(txtCustomerPtn.Text))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter the PTN Number to verify the source category and market before creating this receipt.";
                return;
            }

            string ptnSourceType = null;
            if (!string.IsNullOrWhiteSpace(txtCustomerPtn.Text))
            {
                DataTable ptnMatches = SearchCustomers(txtCustomerPtn.Text.Trim(), "PTN");
                DataRow ptnRecord = SelectCustomerLookupResult(ptnMatches);
                if (ptnRecord == null)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = ptnMatches.Rows.Count == 0
                        ? "No active customer record was found for this PTN Number."
                        : "Multiple source or property records match this PTN. Verify the source category and identification number before continuing.";
                    return;
                }
                ptnSourceType = DbText(ptnRecord["SourceType"]);
                if (!string.Equals(ptnSourceType, "Ota", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(ptnSourceType, "Gale", StringComparison.OrdinalIgnoreCase))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "The PTN does not map to a supported Gale or OTA source.";
                    return;
                }
                int? sourceMarketId = ptnMatches.Columns.Contains("MarketId")
                    ? DbInt(ptnRecord["MarketId"])
                    : null;
                if (!sourceMarketId.HasValue)
                {
                    string mandaiCode = ptnMatches.Columns.Contains("MandaiCode")
                        ? DbText(ptnRecord["MandaiCode"])
                        : null;
                    lblMessage.CssClass = "error";
                    lblMessage.Text = string.IsNullOrWhiteSpace(mandaiCode)
                        ? "The PTN has no active market mapping."
                        : "Mandai Code " + System.Web.HttpUtility.HtmlEncode(mandaiCode) +
                          " does not map to an active Market ID.";
                    return;
                }
                if (sourceMarketId.Value != marketId)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "The selected market does not match the PTN's mapped market.";
                    return;
                }
                if (!string.Equals(key, ptnSourceType, StringComparison.OrdinalIgnoreCase))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Receipt type must match the source classification detected for this PTN.";
                    return;
                }
                if (!Security.CanAccessMarket(sourceMarketId.Value))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "You are not authorized to create a receipt for this PTN's market.";
                    return;
                }
                string mappedSourceNumber = string.Equals(ptnSourceType, "Ota",
                    StringComparison.OrdinalIgnoreCase)
                    ? DbText(ptnRecord["OtaNumber"])
                    : DbText(ptnRecord["GaleNumber"]);
                if (!string.IsNullOrWhiteSpace(mappedSourceNumber) &&
                    !string.Equals(mappedSourceNumber, txtProperty.Text.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "The property number does not match the source record mapped to this PTN.";
                    return;
                }
            }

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
            if (isHawker)
            {
                cgst = 0m;
                sgst = 0m;
                parvana = 0m;
            }
            else if (key == "ota" || key == "gale")
            {
                string sourceType = string.IsNullOrWhiteSpace(ptnSourceType)
                    ? (key == "ota" ? "Ota" : "Gale") : ptnSourceType;
                Market2Rate market2Rate = LoadMarket2Rate(
                    txtCustomerPtn.Text.Trim(), sourceType, txtProperty.Text.Trim());
                if (market2Rate != null && market2Rate.CurrentRent.HasValue &&
                    market2Rate.CurrentRent.Value > 0m &&
                    market2Rate.CurrentRent.Value != baseAmount)
                    overrideReason = "Operator-adjusted Market-2 rent";
                decimal cgstRate, sgstRate;
                if (!TryLoadOtaGaleTaxRates(marketId, market2Rate, out cgstRate, out sgstRate))
                {
                    ShowOtaGaleTaxConfigurationMessage();
                    return;
                }
                cgst = RoundMarket2TaxAmount(baseAmount, cgstRate);
                sgst = RoundMarket2TaxAmount(baseAmount, sgstRate);
                if (market2Rate != null && market2Rate.CurrentParvanaFee.HasValue)
                    parvana = market2Rate.CurrentParvanaFee.Value;
                else if (!TryLoadOtaGaleParvanaFee(out parvana))
                {
                    ShowOtaGaleFeeConfigurationMessage();
                    return;
                }
            }
            else if (isPheriParvana)
            {
                if (tr["FixedBaseAmount"] == DBNull.Value ||
                    Convert.ToDecimal(tr["FixedBaseAmount"]) <= 0m ||
                    tr["FixedCGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(tr["FixedCGSTAmount"]) <= 0m ||
                    tr["FixedSGSTAmount"] == DBNull.Value ||
                    Convert.ToDecimal(tr["FixedSGSTAmount"]) <= 0m)
                {
                    ShowFixedReceiptPricingConfigurationMessage();
                    return;
                }
                else
                {
                    decimal fixedBase = Convert.ToDecimal(tr["FixedBaseAmount"]);
                    cgst = Convert.ToDecimal(tr["FixedCGSTAmount"]);
                    sgst = Convert.ToDecimal(tr["FixedSGSTAmount"]);
                    bool admin = Security.CanManageRates();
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
            decimal currentAmount = baseAmount + cgst + sgst + parvana;
            int? existingCustomerId;
            int? existingPropertyId;
            string targetError;
            if (!TryResolveExistingTarget(marketId, digits, txtProperty.Text.Trim(),
                isPheriParvana, out existingCustomerId, out existingPropertyId, out targetError))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = targetError;
                return;
            }
            FinancialSummary previousSummary = existingCustomerId.HasValue && existingPropertyId.HasValue
                ? ReadFinancialSummary(marketId, existingCustomerId, existingPropertyId,
                    txtCustomerPtn.Text.Trim())
                : ReadFinancialSummary(marketId, null, null, txtCustomerPtn.Text.Trim());
            SetFinancialSummary(previousSummary, currentAmount);
            decimal previousOutstandingAmount = previousSummary.PreviousOutstandingAmount;
            decimal total = currentAmount + previousOutstandingAmount;
            string paymentMode = ddlPaymentMode.SelectedValue;
            var verifiedPayment = Session["VerifiedRazorpayPayment"] as VerifiedRazorpayPayment;
            bool isVerifiedOnlinePayment = paymentMode == "Razorpay" &&
                verifiedPayment != null &&
                verifiedPayment.Receipt != null &&
                verifiedPayment.Receipt.UserId == Security.CurrentUserId() &&
                verifiedPayment.OrderId == hdnRazorpayOrderId.Value;
            decimal amountReceived;
            if (isVerifiedOnlinePayment)
                amountReceived = verifiedPayment.Receipt.AmountReceived;
            else if (!TryParseAmountReceived(Request.Form["amountReceived"], total,
                out amountReceived, out targetError))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = targetError;
                return;
            }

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
                    PreviousAmount = previousSummary.PreviousAmount,
                    PreviousAmountPaid = previousSummary.PreviousAmountPaid,
                    PreviousOutstandingAmount = previousOutstandingAmount,
                    CurrentAmount = currentAmount,
                    AmountReceived = amountReceived,
                    IdempotencyKey = idempotencyKey,
                    CustomerId = existingCustomerId,
                    PropertyId = existingPropertyId,
                    PTNNumber = txtCustomerPtn.Text.Trim(),
                    GaleNumber = txtGaleNumber.Text.Trim(),
                    CustomerBusinessType = txtCustomerBusinessType.Text.Trim(),
                    ApplicantAddress = txtAddress.Text.Trim(),
                    BusinessType = txtBusinessType.Text.Trim(),
                    LicenseValidFrom = isPheriParvana ? (DateTime?)pheriValidFrom : null,
                    Particulars = txtParticulars.Text.Trim(),
                    PethId = pethId,
                    ZoneId = zoneId,
                    GaleProperty = string.Equals(key, "gale", StringComparison.OrdinalIgnoreCase)
                        ? ReadGalePropertySnapshot(existingPropertyId)
                        : null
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
                currentAmount = saved.CurrentAmount;
                previousSummary = new FinancialSummary
                {
                    PreviousAmount = saved.PreviousAmount,
                    PreviousAmountPaid = saved.PreviousAmountPaid,
                    PreviousOutstandingAmount = saved.PreviousOutstandingAmount
                };
                previousOutstandingAmount = saved.PreviousOutstandingAmount;
                existingCustomerId = saved.CustomerId;
                existingPropertyId = saved.PropertyId;
                total = saved.TotalAmount;
                SetFinancialSummary(previousSummary, currentAmount);
            }

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                bool committed = false;
                string verificationQrMarkup = null;
                try
                {
                    using (var existing = new SqlCommand(
                        @"SELECT TOP 1 ReceiptId,ReceiptNumber,Status,IsDeleted
                          FROM dbo.New_Receipts WITH (UPDLOCK,HOLDLOCK)
                          WHERE IdempotencyKey=@IdempotencyKey",
                        connection, transaction))
                    {
                        existing.Parameters.Add("@IdempotencyKey", SqlDbType.VarChar, 64).Value = idempotencyKey;
                        using (var reader = existing.ExecuteReader(CommandBehavior.SingleRow))
                        {
                            if (reader.Read())
                            {
                                long existingReceiptId = Convert.ToInt64(reader["ReceiptId"]);
                                string existingReceiptNumber = Convert.ToString(reader["ReceiptNumber"]);
                                string existingStatus = Convert.ToString(reader["Status"]);
                                bool existingIsDeleted = Convert.ToBoolean(reader["IsDeleted"]);
                                reader.Close();
                                transaction.Rollback();
                                DisplayExistingReceipt(existingReceiptId, existingReceiptNumber,
                                    existingStatus, existingIsDeleted);
                                return;
                            }
                        }
                    }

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
                    if (existingCustomerId.HasValue)
                    {
                        using (var find = new SqlCommand(
                            "SELECT CustomerId FROM Customers WHERE CustomerId=@CustomerId AND MobileNumber=@Mobile",
                            connection, transaction))
                        {
                            find.Parameters.Add("@CustomerId", SqlDbType.Int).Value = existingCustomerId.Value;
                            find.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = digits;
                            object found = find.ExecuteScalar();
                            if (found == null)
                                throw new InvalidOperationException("The selected customer no longer matches this mobile number.");
                            customerId = Convert.ToInt32(found);
                        }
                        using (var update = new SqlCommand(
                            "UPDATE Customers SET FullName=@Name WHERE CustomerId=@Id",
                            connection, transaction))
                        {
                            update.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtCustomer.Text.Trim();
                            update.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                            update.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (var find = new SqlCommand(
                            "SELECT TOP 2 CustomerId FROM Customers WITH (UPDLOCK,HOLDLOCK) WHERE MobileNumber=@Mobile ORDER BY CustomerId",
                            connection, transaction))
                        {
                            find.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = digits;
                            using (var reader = find.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    customerId = reader.GetInt32(0);
                                    if (reader.Read())
                                        throw new InvalidOperationException("Several customers share this mobile number. Search and select the correct customer before creating a receipt.");
                                }
                                else
                                    customerId = 0;
                            }
                        }
                        if (customerId != 0)
                        {
                            using (var update = new SqlCommand(
                                "UPDATE Customers SET FullName=@Name WHERE CustomerId=@Id",
                                connection, transaction))
                            {
                                update.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtCustomer.Text.Trim();
                                update.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                                update.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (var insert = new SqlCommand(
                                "INSERT INTO Customers(MobileNumber,FullName) OUTPUT INSERTED.CustomerId VALUES(@Mobile,@Name)",
                                connection, transaction))
                            {
                                insert.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = digits;
                                insert.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtCustomer.Text.Trim();
                                customerId = Convert.ToInt32(insert.ExecuteScalar());
                            }
                        }
                    }

                    int propertyId;
                    string otaGale = isPheriParvana
                        ? "FERI-PARVANA-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant()
                        : txtProperty.Text.Trim();
                    if (existingPropertyId.HasValue)
                    {
                        using (var findProperty = new SqlCommand(
                            @"SELECT PropertyId FROM PropertyDetails
                              WHERE PropertyId=@PropertyId AND MarketId=@MarketId AND OtaGaleNo=@No",
                            connection, transaction))
                        {
                            findProperty.Parameters.Add("@PropertyId", SqlDbType.Int).Value = existingPropertyId.Value;
                            findProperty.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                            findProperty.Parameters.Add("@No", SqlDbType.VarChar, 50).Value = otaGale;
                            object found = findProperty.ExecuteScalar();
                            if (found == null)
                                throw new InvalidOperationException("The selected property no longer matches this market.");
                            propertyId = Convert.ToInt32(found);
                        }
                    }
                    else
                    {
                        using (var findProperty = new SqlCommand(
                            "SELECT TOP 2 PropertyId FROM PropertyDetails WITH (UPDLOCK,HOLDLOCK) WHERE MarketId=@MarketId AND OtaGaleNo=@No ORDER BY PropertyId",
                            connection, transaction))
                        {
                            findProperty.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                            findProperty.Parameters.Add("@No", SqlDbType.VarChar, 50).Value = otaGale;
                            using (var reader = findProperty.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    propertyId = reader.GetInt32(0);
                                    if (reader.Read())
                                        throw new InvalidOperationException("Several properties share this identification number. Search and select the correct property before creating a receipt.");
                                }
                                else
                                    propertyId = 0;
                            }
                        }
                        if (propertyId == 0)
                        {
                            using (var insertProperty = new SqlCommand(
                                @"INSERT INTO PropertyDetails(CustomerId,MarketId,OtaGaleNo) OUTPUT INSERTED.PropertyId
                                  VALUES(@CustomerId,@MarketId,@No)",
                                connection, transaction))
                            {
                                insertProperty.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                                insertProperty.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                                insertProperty.Parameters.Add("@No", SqlDbType.VarChar, 50).Value = otaGale;
                                propertyId = Convert.ToInt32(insertProperty.ExecuteScalar());
                            }
                        }
                    }

                    if (isVerifiedOnlinePayment)
                    {
                        var saved = verifiedPayment.Receipt;
                        if ((saved.CustomerId.HasValue && saved.CustomerId.Value != customerId) ||
                            (saved.PropertyId.HasValue && saved.PropertyId.Value != propertyId))
                            throw new InvalidOperationException("The verified payment does not match the selected customer and property.");
                        currentAmount = saved.CurrentAmount;
                    }
                    GalePropertySnapshot galePropertySnapshot = null;
                    if (key == "gale")
                    {
                        galePropertySnapshot = isVerifiedOnlinePayment
                            ? verifiedPayment.Receipt.GaleProperty
                            : ReadGalePropertySnapshot(connection, transaction, propertyId);
                        if (galePropertySnapshot != null &&
                            galePropertySnapshot.GSTRegistered == true &&
                            !GalePropertyValidation.IsValidGstin(galePropertySnapshot.GSTIN))
                            throw new InvalidOperationException(
                                "The linked Gale property has an invalid GSTIN. Correct the master record before creating this receipt.");
                    }
                    previousSummary = isPheriParvana
                        ? new FinancialSummary()
                        : ReadFinancialSummary(connection, transaction, marketId,
                            customerId, propertyId, txtCustomerPtn.Text.Trim());
                    previousOutstandingAmount = previousSummary.PreviousOutstandingAmount;
                    total = currentAmount + previousOutstandingAmount;
                    if (amountReceived <= 0m || decimal.Round(amountReceived, 2) != amountReceived ||
                        amountReceived > total)
                        throw new InvalidOperationException(
                            "Amount received must be greater than zero and cannot exceed the current total payable amount.");
                    SetFinancialSummary(previousSummary, currentAmount);

                    var now = DateTime.Now;
                    int startYear = now.Month >= 4 ? now.Year : now.Year - 1;
                    string fy = startYear + "-" + ((startYear + 1) % 100).ToString("00");
                    string receiptNumber;
                    int marketSequenceNumber = 0;
                    if (paymentMode == "Cash" || isVerifiedOnlinePayment)
                    {
                        using (var seq = new SqlCommand(
                            @"SELECT COALESCE(MAX(MarketLastNumber),0)+1
                              FROM dbo.New_Receipts WITH (TABLOCKX,HOLDLOCK)
                              WHERE MarketId=@MarketId AND FinancialYear=@FY",
                            connection, transaction))
                        {
                            seq.Parameters.AddWithValue("@MarketId", marketId);
                            seq.Parameters.AddWithValue("@FY", fy);
                            marketSequenceNumber = Convert.ToInt32(seq.ExecuteScalar());
                            receiptNumber = fy + "-" + marketSequenceNumber.ToString("0000");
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
                        @"INSERT INTO dbo.New_Receipts
                          (ReceiptNumber,MarketId,ReceiptTypeId,CustomerId,PropertyId,EmployeeUserId,IssueDate,FinancialYear,
                           BaseAmount,BaseAmountOverrideReason,CGSTAmount,SGSTAmount,ParvanaFeeAmount,TotalAmount,
                           AmountInWords,PaymentMode,Status,FeriParvanaPermitId,ApplicantAddress,PethId,ZoneId,
                           AccountHeadId,Particulars,DetailAmount,PethNameSnapshot,PreviousPendingAmount,
                           CurrentAmount,TotalPayableAmount,AmountReceived,RemainingPendingAmount,
                           PreviousAmountPaid,PTNNumber,IdempotencyKey,SettlementCreatedAt,SettlementUpdatedAt,
                           MarketLastNumber,TokenCreatedAt,SmsCreatedAt,
                           GaleNoSnapshot,GaleLocationSnapshot,GaleOwnerSnapshot,OwnerAddressSnapshot,
                           OwnerMobileNumberSnapshot,GSTRegisteredSnapshot,GSTINSnapshot,
                           RentTypeSnapshot,RentAmountSnapshot)
                          OUTPUT INSERTED.ReceiptId
                          VALUES
                          (@Number,@MarketId,@TypeId,@CustomerId,@PropertyId,@UserId,SYSUTCDATETIME(),@FY,
                           @Base,@Reason,@CGST,@SGST,@Parvana,@Total,@Words,@Mode,@Status,@PermitId,@Address,@PethId,@ZoneId,
                           @AccountHeadId,@Particulars,@DetailAmount,@PethName,@PreviousPending,@CurrentAmount,
                           @TotalPayable,@AmountReceived,@RemainingPending,@PreviousAmountPaid,@PTNNumber,
                           @IdempotencyKey,SYSUTCDATETIME(),SYSUTCDATETIME(),@MarketLastNumber,NULL,NULL,
                           @GaleNoSnapshot,@GaleLocationSnapshot,@GaleOwnerSnapshot,@OwnerAddressSnapshot,
                           @OwnerMobileNumberSnapshot,@GSTRegisteredSnapshot,@GSTINSnapshot,
                           @RentTypeSnapshot,@RentAmountSnapshot)",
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
                        insertReceipt.Parameters.Add("@AccountHeadId", SqlDbType.Int).Value =
                            isPheriParvana && tr["FixedAccountHeadId"] != DBNull.Value
                                ? tr["FixedAccountHeadId"] : (object)DBNull.Value;
                        insertReceipt.Parameters.Add("@Particulars", SqlDbType.NVarChar, 600).Value =
                            permitId != 0 ? (object)txtParticulars.Text.Trim() : DBNull.Value;
                        insertReceipt.Parameters.Add("@DetailAmount", SqlDbType.Decimal).Value =
                            permitId != 0 ? (object)baseAmount : DBNull.Value;
                        insertReceipt.Parameters.Add("@PethName", SqlDbType.NVarChar, 300).Value =
                            ddlPeth.SelectedItem == null ? (object)DBNull.Value : ddlPeth.SelectedItem.Text;
                        insertReceipt.Parameters.Add("@PreviousPending", SqlDbType.Decimal).Value = previousOutstandingAmount;
                        insertReceipt.Parameters.Add("@CurrentAmount", SqlDbType.Decimal).Value = currentAmount;
                        insertReceipt.Parameters.Add("@TotalPayable", SqlDbType.Decimal).Value = total;
                        insertReceipt.Parameters.Add("@AmountReceived", SqlDbType.Decimal).Value = amountReceived;
                        insertReceipt.Parameters.Add("@RemainingPending", SqlDbType.Decimal).Value = total - amountReceived;
                        insertReceipt.Parameters.Add("@PreviousAmountPaid", SqlDbType.Decimal).Value =
                            previousSummary.PreviousAmountPaid;
                        insertReceipt.Parameters.Add("@PTNNumber", SqlDbType.NVarChar, 30).Value =
                            string.IsNullOrWhiteSpace(txtCustomerPtn.Text)
                                ? (object)DBNull.Value : txtCustomerPtn.Text.Trim();
                        insertReceipt.Parameters.Add("@IdempotencyKey", SqlDbType.VarChar, 64).Value =
                            idempotencyKey;
                        insertReceipt.Parameters.Add("@MarketLastNumber", SqlDbType.Int).Value = marketSequenceNumber;
                        AddGalePropertySnapshotParameters(insertReceipt, galePropertySnapshot);
                        receiptId = Convert.ToInt64(insertReceipt.ExecuteScalar());
                    }

                    string gatewayResponse = isVerifiedOnlinePayment
                        ? new JavaScriptSerializer().Serialize(new
                        {
                            orderResponse = verifiedPayment.Receipt.OrderResponseJson,
                            paymentId = verifiedPayment.PaymentId
                        })
                        : null;
                    string paymentSnapshot = new JavaScriptSerializer().Serialize(new
                    {
                        customerId = customerId,
                        propertyId = propertyId,
                        ptnNumber = txtCustomerPtn.Text.Trim(),
                        receiptNumber = receiptNumber,
                        totalPayableAmount = total,
                        amountReceived = amountReceived,
                        remainingOutstandingAmount = total - amountReceived,
                        paymentMode = paymentMode,
                        financialYear = fy,
                        createdBy = Security.CurrentUserId()
                    });
                    using (var payment = new SqlCommand(
                        @"INSERT INTO dbo.Payment
                          (RecordType,CustomerId,PropertyId,Amount,Status,PaymentMode,Gateway,GatewayOrderId,
                           TransactionId,GatewayPaymentId,TransactionReference,ReceiptDataJson,GatewayResponseJson,
                           ConfirmedAt,PaymentDate,CreatedBy,FinancialYear)
                          VALUES('PaymentTransaction',@CustomerId,@PropertyId,@Amount,'Success',@PaymentMode,
                                 @Gateway,@OrderId,@TransactionId,@GatewayPaymentId,@ReceiptNumber,@PaymentSnapshot,
                                 @GatewayResponse,SYSUTCDATETIME(),SYSUTCDATETIME(),@UserId,@FY)",
                        connection, transaction))
                    {
                        payment.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                        payment.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                        payment.Parameters.Add("@Amount", SqlDbType.Decimal).Value = amountReceived;
                        payment.Parameters.Add("@PaymentMode", SqlDbType.VarChar, 20).Value = paymentMode;
                        payment.Parameters.Add("@Gateway", SqlDbType.VarChar, 30).Value =
                            isVerifiedOnlinePayment ? (object)"RAZORPAY" : DBNull.Value;
                        payment.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value =
                            isVerifiedOnlinePayment ? (object)verifiedPayment.OrderId : DBNull.Value;
                        payment.Parameters.Add("@TransactionId", SqlDbType.VarChar, 100).Value =
                            isVerifiedOnlinePayment ? (object)verifiedPayment.PaymentId : DBNull.Value;
                        payment.Parameters.Add("@GatewayPaymentId", SqlDbType.VarChar, 100).Value =
                            isVerifiedOnlinePayment ? (object)verifiedPayment.PaymentId : DBNull.Value;
                        payment.Parameters.Add("@ReceiptNumber", SqlDbType.NVarChar, 240).Value = receiptNumber;
                        payment.Parameters.Add("@PaymentSnapshot", SqlDbType.NVarChar, -1).Value = paymentSnapshot;
                        payment.Parameters.Add("@GatewayResponse", SqlDbType.NVarChar, -1).Value =
                            (object)gatewayResponse ?? DBNull.Value;
                        payment.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        payment.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value = fy;
                        payment.ExecuteNonQuery();
                    }

                    ReceiptVerificationService.IssuedToken verification =
                        ReceiptVerificationService.Create(connection, transaction, receiptId, Request.Url);
                    verificationQrMarkup = verification.QrMarkup();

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
                            { "previousAmount", previousSummary.PreviousAmount },
                            { "previousAmountPaid", previousSummary.PreviousAmountPaid },
                            { "previousOutstandingAmount", previousOutstandingAmount },
                            { "currentAmount", currentAmount },
                            { "totalAmount", total },
                            { "amountReceived", amountReceived },
                            { "remainingOutstandingAmount", total - amountReceived },
                            { "paymentMode", paymentMode },
                            { "status", "Paid" }
                        }, true, null);

                    if (isVerifiedOnlinePayment)
                    {
                        using (var complete = new SqlCommand(
                            @"UPDATE dbo.Payment
                              SET Status='Completed',ReceiptDataJson=N'{}',TransactionReference=@ReceiptNumber,
                                  CompletedAt=SYSUTCDATETIME()
                              WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId
                                AND CreatedBy=@UserId AND Status='Pending'",
                            connection, transaction))
                        {
                            complete.Parameters.Add("@ReceiptNumber", SqlDbType.NVarChar, 240).Value = receiptNumber;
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
                    ltVerificationQr.Text = verificationQrMarkup;
                    ltResultDetails.Text = BuildReceiptDetails(
                        baseAmount, cgst, sgst, parvana, currentAmount,
                        previousSummary.PreviousAmount, previousSummary.PreviousAmountPaid,
                        previousOutstandingAmount, total, amountReceived, total - amountReceived,
                        paymentMode, txtCustomerPtn.Text.Trim(), txtCustomer.Text.Trim(), digits,
                        isPheriParvana, isHawker, galePropertySnapshot,
                        isVerifiedOnlinePayment ? verifiedPayment.PaymentId : null,
                        isVerifiedOnlinePayment ? verifiedPayment.OrderId : null,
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

        string CurrentIdempotencyKey()
        {
            string key = ViewState["ReceiptPaymentIdempotencyKey"] as string;
            Guid parsed;
            if (!Guid.TryParseExact(key, "N", out parsed))
            {
                key = Guid.NewGuid().ToString("N");
                ViewState["ReceiptPaymentIdempotencyKey"] = key;
            }
            return key;
        }

        bool TryShowExistingReceipt(string idempotencyKey)
        {
            DataTable existing = Database.Table(
                @"SELECT TOP 1 ReceiptId,ReceiptNumber,Status,IsDeleted
                  FROM dbo.New_Receipts WHERE IdempotencyKey=@IdempotencyKey",
                new SqlParameter("@IdempotencyKey", SqlDbType.VarChar, 64) { Value = idempotencyKey });
            if (existing.Rows.Count == 0)
                return false;

            DataRow row = existing.Rows[0];
            DisplayExistingReceipt(Convert.ToInt64(row["ReceiptId"]),
                Convert.ToString(row["ReceiptNumber"]),
                Convert.ToString(row["Status"]),
                Convert.ToBoolean(row["IsDeleted"]));
            return true;
        }

        void DisplayExistingReceipt(long receiptId, string receiptNumber, string status, bool isDeleted)
        {
            pnlForm.Visible = false;
            pnlResult.Visible = true;
            ltReceiptNumber.Text = System.Web.HttpUtility.HtmlEncode(receiptNumber ?? "");
            ltResultDetails.Text = "";
            hlDownloadPdf.Visible = !isDeleted && status == "Paid";
            if (hlDownloadPdf.Visible)
                hlDownloadPdf.NavigateUrl = ResolveUrl("~/ReceiptPdf.aspx?id=" + receiptId);
            lblMessage.CssClass = "success";
            lblMessage.Text = isDeleted
                ? "This payment submission was already processed, but its receipt is inactive. No duplicate payment was created."
                : "This payment was already processed. The existing receipt is shown below; no duplicate payment was created.";
        }

        static bool TryParseAmountReceived(string rawAmount, decimal totalPayable,
            out decimal amountReceived, out string error)
        {
            amountReceived = 0m;
            error = null;
            if (string.IsNullOrWhiteSpace(rawAmount) ||
                !decimal.TryParse(rawAmount.Trim(), NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out amountReceived))
            {
                error = "Enter a valid Amount Received.";
                return false;
            }
            if (amountReceived <= 0m)
            {
                error = "Amount Received must be greater than zero.";
                return false;
            }
            if (decimal.Round(amountReceived, 2) != amountReceived)
            {
                error = "Amount Received can have at most two decimal places.";
                return false;
            }
            if (amountReceived > totalPayable)
            {
                error = "Amount Received cannot exceed the total payable amount.";
                return false;
            }
            return true;
        }

        protected string DisplayedAmountReceived()
        {
            string pendingAmount = ViewState["PendingRazorpayAmountReceived"] as string;
            if (!string.IsNullOrEmpty(hdnRazorpayOrderId.Value) && !string.IsNullOrEmpty(pendingAmount))
                return pendingAmount;
            return Request.Form["amountReceived"] ?? "";
        }

        void SetSmsResult(ReceiptSmsService.SendResult result)
        {
            lblMessage.CssClass = result.Sent ? "success" : "error";
            lblMessage.Text = result.Message;
        }

        string BuildReceiptDetails(
            decimal baseAmount, decimal cgst, decimal sgst, decimal fee, decimal currentAmount,
            decimal previousAmount, decimal previousAmountPaid, decimal previousOutstandingAmount,
            decimal total, decimal amountReceived, decimal remainingAmount,
            string paymentMode, string ptnNumber, string customerName, string customerMobile,
            bool isPheriParvana, bool isHawker, GalePropertySnapshot galeProperty,
            string transactionId, string gatewayOrderId,
            string address, string businessType, DateTime validFrom,
            string particulars, string pethName, string zoneName)
        {
            var html = new System.Text.StringBuilder();
            html.Append("<dl class=\"receipt-summary\">");
            AppendReceiptDetail(html, "Customer", customerName);
            AppendReceiptDetail(html, "Mobile", customerMobile);
            AppendReceiptDetail(html, "Peth", pethName);
            if (!string.IsNullOrWhiteSpace(zoneName))
                AppendReceiptDetail(html, "Zone", zoneName);
            if (!string.IsNullOrWhiteSpace(ptnNumber))
                AppendReceiptDetail(html, "PTN number", ptnNumber);
            if (galeProperty != null)
            {
                AppendReceiptDetail(html, "Gale No", galeProperty.GaleNo);
                AppendReceiptDetail(html, "Gale Location", galeProperty.GaleLocation);
                AppendReceiptDetail(html, "Gale Owner", galeProperty.GaleOwner);
                AppendReceiptDetail(html, "Owner address", galeProperty.OwnerAddress);
                AppendReceiptDetail(html, "Owner mobile", galeProperty.OwnerMobileNumber);
                if (galeProperty.GSTRegistered.HasValue)
                {
                    AppendReceiptDetail(html, "GST registered",
                        galeProperty.GSTRegistered.Value ? "Yes" : "No");
                    if (galeProperty.GSTRegistered.Value)
                        AppendReceiptDetail(html, "GSTIN", galeProperty.GSTIN);
                }
                AppendReceiptDetail(html, "Rent type", galeProperty.RentType);
                if (galeProperty.RentAmount.HasValue)
                    AppendReceiptDetail(html, "Applicable rent",
                        "₹" + galeProperty.RentAmount.Value.ToString("N2"), true);
            }
            if (previousAmount > 0m || previousAmountPaid > 0m || previousOutstandingAmount > 0m)
            {
                AppendReceiptDetail(html, "Previous amount", "₹" + previousAmount.ToString("N2"), true);
                AppendReceiptDetail(html, "Previous amount paid", "₹" + previousAmountPaid.ToString("N2"), true);
                AppendReceiptDetail(html, "Previous outstanding", "₹" + previousOutstandingAmount.ToString("N2"), true);
            }
            AppendReceiptDetail(html, "Base amount", "₹" + baseAmount.ToString("N2"), true);
            if (isHawker)
                AppendReceiptDetail(html, "GST", "Not applicable");
            else
            {
                AppendReceiptDetail(html, "CGST", "₹" + cgst.ToString("N2"), true);
                AppendReceiptDetail(html, "SGST", "₹" + sgst.ToString("N2"), true);
            }
            AppendReceiptDetail(html, "Fee", "₹" + fee.ToString("N2"), true);
            AppendReceiptDetail(html, "Current amount", "₹" + currentAmount.ToString("N2"), true);
            html.Append("<div class=\"receipt-detail-row receipt-total\"><dt>Total payable</dt><dd>₹")
                .Append(total.ToString("N2"))
                .Append("</dd></div>");
            AppendReceiptDetail(html, "Amount received this transaction", "₹" + amountReceived.ToString("N2"), true);
            AppendReceiptDetail(html, "Remaining outstanding", "₹" + remainingAmount.ToString("N2"), true);
            AppendReceiptDetail(html, "Payment mode", paymentMode);
            AppendReceiptDetail(html, "Transaction ID", transactionId);
            AppendReceiptDetail(html, "Gateway order ID", gatewayOrderId);
            AppendReceiptDetail(html, "Payment date", DateTime.Now.ToString("dd-MM-yyyy HH:mm"));
            AppendReceiptDetail(html, "Payment status", remainingAmount > 0m ? "Partially paid" : "Paid");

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
            if (string.IsNullOrWhiteSpace(value))
                return;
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
                    @"UPDATE dbo.Payment
                      SET Status='Expired',ReceiptDataJson=N'{}'
                      WHERE RecordType='PendingReceiptPayment' AND Status='Pending'
                        AND CreatedAt<DATEADD(DAY,-1,SYSUTCDATETIME())");
                DataTable pending = Database.Table(
                    @"SELECT TOP 1 GatewayOrderId,ReceiptDataJson,Amount
                      FROM dbo.Payment
                      WHERE RecordType='PendingReceiptPayment' AND Status='Pending'
                        AND TransactionReference=@IdempotencyKey AND CreatedBy=@UserId",
                    new SqlParameter("@IdempotencyKey", SqlDbType.NVarChar, 240) { Value = receipt.IdempotencyKey },
                    new SqlParameter("@UserId", SqlDbType.Int) { Value = receipt.UserId });
                if (pending.Rows.Count > 0)
                {
                    PendingRazorpayReceipt saved = new JavaScriptSerializer().Deserialize<PendingRazorpayReceipt>(
                        Convert.ToString(pending.Rows[0]["ReceiptDataJson"]));
                    string savedOrderId = Convert.ToString(pending.Rows[0]["GatewayOrderId"]);
                    if (saved == null || string.IsNullOrWhiteSpace(saved.OrderId) ||
                        !string.Equals(saved.OrderId, savedOrderId, StringComparison.Ordinal) ||
                        pending.Rows[0]["Amount"] == DBNull.Value ||
                        saved.AmountReceived != Convert.ToDecimal(pending.Rows[0]["Amount"]) ||
                        saved.UserId != Security.CurrentUserId() ||
                        !Security.CanAccessReceiptType(saved.TypeName))
                        throw new InvalidOperationException("The existing online payment request could not be resumed.");
                    ApplyPendingRazorpayReceipt(saved);
                    OpenRazorpayCheckout(saved.OrderId);
                    return;
                }

                string reference = "PAY-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
                var gateway = RazorpayGateway.CreateOrder(0, receipt.AmountReceived, reference);
                receipt.OrderId = gateway.OrderId;
                receipt.OrderResponseJson = gateway.ResponseJson;
                ViewState["PendingRazorpayAmountReceived"] =
                    receipt.AmountReceived.ToString("0.00", CultureInfo.InvariantCulture);

                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    using (var insert = new SqlCommand(
                        @"INSERT INTO dbo.Payment
                          (RecordType,CustomerId,PropertyId,Amount,Gateway,GatewayOrderId,CreatedBy,
                           PaymentMode,ReceiptDataJson,TransactionReference,InitiatedAt,FinancialYear,Status)
                          VALUES('PendingReceiptPayment',@CustomerId,@PropertyId,@Amount,'RAZORPAY',@OrderId,
                                 @UserId,'Razorpay',@ReceiptDataJson,@IdempotencyKey,SYSUTCDATETIME(),@FY,'Pending')",
                        connection, transaction))
                    {
                        insert.Parameters.Add("@CustomerId", SqlDbType.Int).Value =
                            receipt.CustomerId.HasValue ? (object)receipt.CustomerId.Value : DBNull.Value;
                        insert.Parameters.Add("@PropertyId", SqlDbType.Int).Value =
                            receipt.PropertyId.HasValue ? (object)receipt.PropertyId.Value : DBNull.Value;
                        insert.Parameters.Add("@Amount", SqlDbType.Decimal).Value = receipt.AmountReceived;
                        insert.Parameters.Add("@OrderId", SqlDbType.VarChar, 100).Value = gateway.OrderId;
                        insert.Parameters.Add("@UserId", SqlDbType.Int).Value = receipt.UserId;
                        insert.Parameters.Add("@ReceiptDataJson", SqlDbType.NVarChar, -1).Value =
                            new JavaScriptSerializer().Serialize(receipt);
                        insert.Parameters.Add("@IdempotencyKey", SqlDbType.NVarChar, 240).Value =
                            receipt.IdempotencyKey;
                        DateTime now = DateTime.Now;
                        int startYear = now.Month >= 4 ? now.Year : now.Year - 1;
                        insert.Parameters.Add("@FY", SqlDbType.VarChar, 7).Value =
                            startYear + "-" + ((startYear + 1) % 100).ToString("00");
                        insert.ExecuteNonQuery();
                    }
                    AuditLogger.Write(connection, transaction, Context, "PAYMENT_INITIATED",
                        "OnlinePayment", gateway.OrderId,
                        "Online payment was initiated; no receipt has been created yet.", null,
                        new System.Collections.Generic.Dictionary<string, object>
                        {
                            { "amount", receipt.AmountReceived },
                            { "totalPayableAmount", receipt.TotalAmount },
                            { "status", "Pending" }
                        }, true, null);
                    transaction.Commit();
                }

                OpenRazorpayCheckout(gateway.OrderId);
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

        void OpenRazorpayCheckout(string orderId)
        {
            hdnRazorpayOrderId.Value = orderId;
            pnlResult.Visible = false;
            pnlForm.Visible = true;
            lblMessage.CssClass = "success";
            lblMessage.Text = "Complete the online payment. No receipt will be created unless payment succeeds.";

            string keyId = ConfigurationManager.AppSettings["Razorpay:KeyId"];
            string script =
                "if(typeof Razorpay==='undefined'){alert('Razorpay checkout could not load.');}" +
                "else{var options={key:" + JavaScriptString(keyId) +
                ",order_id:" + JavaScriptString(orderId) +
                ",name:'Mandai System',description:'Receipt payment'," +
                "handler:function(response){document.getElementById('" + hdnRazorpayPaymentId.ClientID +
                "').value=response.razorpay_payment_id;document.getElementById('" + hdnRazorpaySignature.ClientID +
                "').value=response.razorpay_signature;document.getElementById('" + hdnRazorpayOrderId.ClientID +
                "').value=response.razorpay_order_id||" + JavaScriptString(orderId) +
                ";__doPostBack('" + btnVerifyRazorpay.UniqueID + "','');}," +
                "modal:{ondismiss:function(){document.getElementById('" + hdnRazorpayCancelled.ClientID +
                "').value='1';__doPostBack('" + btnCancelRazorpay.UniqueID + "','');}}};" +
                "new Razorpay(options).open();}";
            ScriptManager.RegisterStartupScript(this, GetType(), "openRazorpay", script, true);
        }

        void ApplyPendingRazorpayReceipt(PendingRazorpayReceipt receipt)
        {
            ddlMarket.SelectedValue = receipt.MarketId.ToString(CultureInfo.InvariantCulture);
            ddlType.SelectedValue = receipt.ReceiptTypeId.ToString(CultureInfo.InvariantCulture);
            ddlPeth.SelectedValue = receipt.PethId.ToString(CultureInfo.InvariantCulture);
            if (receipt.ZoneId.HasValue)
                ddlZone.SelectedValue = receipt.ZoneId.Value.ToString(CultureInfo.InvariantCulture);
            txtMobile.Text = receipt.CustomerMobile;
            txtCustomer.Text = receipt.CustomerName;
            txtProperty.Text = receipt.PropertyNumber;
            txtCustomerPtn.Text = receipt.PTNNumber ?? "";
            txtGaleNumber.Text = receipt.GaleNumber ?? "";
            txtCustomerBusinessType.Text = receipt.CustomerBusinessType ?? "";
            bool isGale = string.Equals(receipt.TypeName, "Gale", StringComparison.OrdinalIgnoreCase);
            pnlRecordType.Visible = isGale;
            ltRecordType.Text = isGale ? "Gale" : "";
            DisplayGalePropertyInformation(
                isGale ? receipt.GaleProperty : null,
                isGale && receipt.GaleProperty == null,
                null);
            hfCustomerId.Value = receipt.CustomerId.HasValue
                ? receipt.CustomerId.Value.ToString(CultureInfo.InvariantCulture)
                : "";
            hfPropertyId.Value = receipt.PropertyId.HasValue
                ? receipt.PropertyId.Value.ToString(CultureInfo.InvariantCulture)
                : "";
            SetFinancialSummary(new FinancialSummary
            {
                PreviousAmount = receipt.PreviousAmount,
                PreviousAmountPaid = receipt.PreviousAmountPaid,
                PreviousOutstandingAmount = receipt.PreviousOutstandingAmount
            }, receipt.CurrentAmount);
            txtBaseAmount.Text = receipt.BaseAmount.ToString(CultureInfo.InvariantCulture);
            txtAddress.Text = receipt.ApplicantAddress;
            txtBusinessType.Text = receipt.BusinessType;
            txtDateFrom.Text = receipt.LicenseValidFrom.HasValue
                ? receipt.LicenseValidFrom.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "";
            txtDateTo.Text = receipt.LicenseValidFrom.HasValue
                ? GetFinancialYearEnd(receipt.LicenseValidFrom.Value).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : "";
            txtParticulars.Text = receipt.Particulars;
            ddlPaymentMode.SelectedValue = "Razorpay";
            ViewState["ReceiptPaymentIdempotencyKey"] = receipt.IdempotencyKey;
            ViewState["PendingRazorpayAmountReceived"] =
                receipt.AmountReceived.ToString("0.00", CultureInfo.InvariantCulture);
        }

        protected void btnCancelRazorpay_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!RequireReceiptCreationPermission())
                return;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                int updated;
                using (var command = new SqlCommand(
                    @"UPDATE dbo.Payment SET Status='Cancelled',ReceiptDataJson=N'{}'
                      WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId
                        AND CreatedBy=@UserId AND Status='Pending'",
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
                  FROM dbo.Payment p
                  INNER JOIN dbo.New_Receipts r ON r.ReceiptId=p.ReceiptId
                  INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                  WHERE p.RecordType='Payment' AND p.GatewayOrderId=@OrderId",
                new SqlParameter("@OrderId", orderId));
            if (attempt.Rows.Count == 0) return;
            DataRow row = attempt.Rows[0];
            string typeName = Convert.ToString(row["TypeName"]);
            if (!Security.CanAccessReceiptType(typeName) ||
                (Security.IsPheriParvanaType(typeName) &&
                 Convert.ToInt32(row["EmployeeUserId"]) != Security.CurrentUserId()))
                return;
            object receiptId = row["ReceiptId"];
            Database.Execute("DELETE FROM dbo.Payment WHERE RecordType='Payment' AND ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
            Database.Execute("DELETE FROM dbo.New_Receipts WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
        }

        void DeleteRazorpayAttempt(long receiptId)
        {
            Database.Execute("DELETE FROM dbo.Payment WHERE RecordType='Payment' AND ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
            Database.Execute("DELETE FROM dbo.New_Receipts WHERE ReceiptId=@ReceiptId",
                new SqlParameter("@ReceiptId", receiptId));
        }

        protected void btnVerifyRazorpay_Click(object sender, EventArgs e)
        {
            Security.RequireLogin();
            if (!RequireReceiptCreationPermission())
                return;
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
                @"SELECT GatewayOrderId AS OrderId,CreatedBy AS UserId,ReceiptDataJson,Status,ReceiptId,
                         TransactionReference,Amount
                  FROM dbo.Payment
                  WHERE RecordType='PendingReceiptPayment' AND GatewayOrderId=@OrderId AND CreatedBy=@UserId",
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
            if (status == "Completed")
            {
                object completedReceiptId = row["ReceiptId"] == DBNull.Value
                    ? (object)DBNull.Value : Convert.ToInt64(row["ReceiptId"]);
                object completedReceiptNumber = Convert.ToString(row["TransactionReference"]);
                DataTable completedReceipt = Database.Table(
                    @"SELECT r.ReceiptId,r.ReceiptNumber,rt.TypeName
                      FROM dbo.New_Receipts r
                      INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                      WHERE r.EmployeeUserId=@UserId AND r.Status='Paid'
                        AND ((@ReceiptId IS NOT NULL AND r.ReceiptId=@ReceiptId)
                             OR (@ReceiptNumber IS NOT NULL AND r.ReceiptNumber=@ReceiptNumber))",
                    new SqlParameter("@ReceiptId", SqlDbType.BigInt) { Value = completedReceiptId },
                    new SqlParameter("@ReceiptNumber", SqlDbType.NVarChar, 240)
                    {
                        Value = string.IsNullOrWhiteSpace(Convert.ToString(completedReceiptNumber))
                            ? (object)DBNull.Value : completedReceiptNumber
                    },
                    new SqlParameter("@UserId", Security.CurrentUserId()));
                if (completedReceipt.Rows.Count == 1 &&
                    Security.CanAccessReceiptType(Convert.ToString(completedReceipt.Rows[0]["TypeName"])))
                {
                    DisplayExistingReceipt(
                        Convert.ToInt64(completedReceipt.Rows[0]["ReceiptId"]),
                        Convert.ToString(completedReceipt.Rows[0]["ReceiptNumber"]),
                        "Paid", false);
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
            if (pendingReceipt != null && pendingReceipt.AmountReceived <= 0m)
                pendingReceipt.AmountReceived = row["Amount"] == DBNull.Value
                    ? pendingReceipt.TotalAmount : Convert.ToDecimal(row["Amount"]);
            if (pendingReceipt != null && row["Amount"] != DBNull.Value &&
                pendingReceipt.AmountReceived != Convert.ToDecimal(row["Amount"]))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "The saved online payment amount does not match the payment order.";
                return;
            }
            if (pendingReceipt != null && string.IsNullOrWhiteSpace(pendingReceipt.IdempotencyKey))
                pendingReceipt.IdempotencyKey = CurrentIdempotencyKey();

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

            ApplyPendingRazorpayReceipt(pendingReceipt);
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
            if (!RequireReceiptCreationPermission())
                return;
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
                          FROM dbo.Payment p INNER JOIN dbo.New_Receipts r ON r.ReceiptId=p.ReceiptId
                          INNER JOIN ReceiptTypes rt ON rt.ReceiptTypeId=r.ReceiptTypeId
                          WHERE p.RecordType='Payment'
                            AND (p.GatewayOrderId=@OrderId OR p.TransactionId=@OrderId)",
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
                        @"SELECT COALESCE(MAX(MarketLastNumber),0)+1
                          FROM dbo.New_Receipts WITH (TABLOCKX,HOLDLOCK)
                          WHERE MarketId=@MarketId AND FinancialYear=@FY",
                        connection, transaction))
                    {
                        seq.Parameters.AddWithValue("@MarketId", marketId);
                        seq.Parameters.AddWithValue("@FY", financialYear);
                        nextNumber = Convert.ToInt32(seq.ExecuteScalar());
                    }

                    string finalNumber = financialYear + "-" + nextNumber.ToString("0000");
                    using (var updateReceipt = new SqlCommand(
                        @"UPDATE dbo.New_Receipts SET ReceiptNumber=@Number,Status='Paid',
                          MarketLastNumber=@MarketLastNumber,UpdatedAt=SYSUTCDATETIME()
                          WHERE ReceiptId=@ReceiptId",
                        connection, transaction))
                    {
                        updateReceipt.Parameters.AddWithValue("@Number", finalNumber);
                        updateReceipt.Parameters.AddWithValue("@MarketLastNumber", nextNumber);
                        updateReceipt.Parameters.AddWithValue("@ReceiptId", receiptId);
                        if (updateReceipt.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The receipt could not be marked as paid.");
                    }
                    using (var updatePayment = new SqlCommand(
                        @"UPDATE dbo.Payment SET Status='Success',TransactionId=@PaymentId,
                          GatewayResponseJson=COALESCE(GatewayResponseJson,'') + @PaymentInfo,ConfirmedAt=SYSUTCDATETIME()
                          WHERE RecordType='Payment' AND ReceiptId=@ReceiptId",
                        connection, transaction))
                    {
                        updatePayment.Parameters.AddWithValue("@PaymentId", paymentId);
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
