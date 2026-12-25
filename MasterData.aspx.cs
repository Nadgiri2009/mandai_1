using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web;
using System.Web.UI.WebControls;

namespace MandaiSystem
{
    public partial class MasterData : System.Web.UI.Page
    {
        const string PethPreviewSession = "MasterData.PethPreview";
        const string PethPreviewFileNameSession = "MasterData.PethPreviewFileName";
        const string CustomerPreviewSession = "MasterData.CustomerPreview";
        const string CustomerPreviewFileNameSession = "MasterData.CustomerPreviewFileName";
        const string Market2PreviewSession = "MasterData.Market2Preview";
        const string Market2PreviewFileNameSession = "MasterData.Market2PreviewFileName";
        const string Market2SourceHashSession = "MasterData.Market2SourceHash";
        static readonly string Market2RowsCte =
            @";WITH Market2Rows AS
              (
                  SELECT h.ImportId,s.WorksheetName AS SourceSheet,s.WorksheetRow AS ExcelRowNumber,
                         JSON_VALUE(s.RecordJson,'$.RecordKind') AS RecordKind,
                         JSON_VALUE(s.RecordJson,'$.SourceId') AS SourceId,
                         JSON_VALUE(s.RecordJson,'$.SrNo') AS SrNo,
                         JSON_VALUE(s.RecordJson,'$.MandaiCode') AS MandaiCode,
                         JSON_VALUE(s.RecordJson,'$.GalaOteNumber') AS GalaOteNumber,
                         JSON_VALUE(s.RecordJson,'$.PTNNumber') AS PTNNumber,
                         JSON_VALUE(s.RecordJson,'$.FirstNameMr') AS FirstNameMr,
                         JSON_VALUE(s.RecordJson,'$.MiddleNameMr') AS MiddleNameMr,
                         JSON_VALUE(s.RecordJson,'$.LastNameMr') AS LastNameMr,
                         JSON_VALUE(s.RecordJson,'$.BusinessType') AS BusinessType,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.MonthlyRent')) AS MonthlyRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousRent')) AS PreviousRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousCst')) AS PreviousCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousGst')) AS PreviousGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousParvanaFee')) AS PreviousParvanaFee,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousSevakar')) AS PreviousSevakar,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.PreviousTotal')) AS PreviousTotal,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentRent')) AS CurrentRent,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentCst')) AS CurrentCst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentGst')) AS CurrentGst,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentParvanaFee')) AS CurrentParvanaFee,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentSevakar')) AS CurrentSevakar,
                         TRY_CONVERT(DECIMAL(18,2),JSON_VALUE(s.RecordJson,'$.CurrentTotal')) AS CurrentTotal,
                         TRY_CONVERT(DECIMAL(18,4),JSON_VALUE(s.RecordJson,'$.GalaArea')) AS GalaArea,
                         JSON_VALUE(s.RecordJson,'$.GalaAreaUnit') AS GalaAreaUnit,
                         JSON_QUERY(s.RecordJson,'$.RawDataJson') AS RawDataJson
                  FROM dbo.ExcelImportStaging s
                  INNER JOIN dbo.ExcelImportBatch b
                    ON b.BatchId=s.BatchId AND b.Status='Imported'
                  INNER JOIN dbo.MasterImportHistory h
                    ON h.BatchId=s.BatchId AND h.MasterType='Market2' AND h.Status='Committed'
                  WHERE s.IsValid=1 AND s.IsImported=1
              ) ";

        protected void Page_Load(object sender, EventArgs e)
        {
            ((Panel)pnlCustomers.FindControl("pnlGaleSensitiveDetails")).Visible =
                Security.CanViewSensitivePropertyDetails();
            if (!Security.CanManageMasterData())
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "MasterData", null,
                    "Unauthorized attempt to open master-data management.",
                    null, null, false, "MasterData.Manage is required.");
                Response.StatusCode = 403;
                Response.Redirect("~/Dashboard.aspx");
                return;
            }
            if (!IsPostBack)
            {
                string section = Request.QueryString["section"];
                if (section == "Gale" || section == "Ota" || section == "Market2" || section == "Zone")
                    ddlSection.SelectedValue = section;
                else ddlSection.SelectedValue = "Peth";
                ShowSection();
                LoadGalePropertyMarkets();
                LoadPeth();
                LoadCustomers();
                if (ddlSection.SelectedValue == "Market2")
                    LoadMarket2Records();
                LoadZones();
            }
        }

        protected void ddlSection_SelectedIndexChanged(object sender, EventArgs e)
        {
            Session.Remove(CustomerPreviewSession);
            Session.Remove(CustomerPreviewFileNameSession);
            gvCustomerPreview.DataSource = null;
            gvCustomerPreview.DataBind();
            lblCustomerPreview.Text = "";
            btnCommitCustomer.Visible = false;
            btnCancelCustomer.Visible = false;
            ClearMarket2Preview();
            ShowSection();
            LoadGalePropertyMarkets();
            LoadCustomers();
            if (ddlSection.SelectedValue == "Market2")
                LoadMarket2Records();
        }

        void ShowSection()
        {
            string section = ddlSection.SelectedValue;
            pnlPeth.Visible = section == "Peth";
            pnlCustomers.Visible = section == "Gale" || section == "Ota";
            pnlMarket2.Visible = section == "Market2";
            pnlZones.Visible = section == "Zone";
            ((Panel)pnlCustomers.FindControl("pnlGalePropertyAdmin")).Visible = section == "Gale";
            pnlCustomerOtaNumber.Visible = section == "Ota";
            ltCustomerTitle.Text = section == "Ota"
                ? "Ota Customer Master"
                : "Gale Customer Master";
        }

        void LoadGalePropertyMarkets()
        {
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            marketList.DataSource = Database.Table(
                "SELECT MarketId,MarketName FROM dbo.Markets WHERE IsActive=1 ORDER BY MarketName");
            marketList.DataTextField = "MarketName";
            marketList.DataValueField = "MarketId";
            marketList.DataBind();
            marketList.Items.Insert(0, new ListItem("Select market...", ""));
        }

        protected void btnFindGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;
            BindGaleProperties();
        }

        void BindGaleProperties()
        {
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            var searchBox = (TextBox)pnlCustomers.FindControl("txtGalePropertySearch");
            var grid = (GridView)pnlCustomers.FindControl("gvGaleProperties");
            int marketId;
            if (!int.TryParse(marketList.SelectedValue, out marketId))
            {
                grid.DataSource = null;
                grid.DataBind();
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a market before searching for a Gale property.";
                return;
            }

            string search = (searchBox.Text ?? "").Trim();
            var properties = Database.Table(
                @"SELECT DISTINCT pd.PropertyId,pd.OtaGaleNo,i.PtnNumber,c.FullName
                  FROM dbo.PropertyDetails pd
                  INNER JOIN dbo.Markets m ON m.MarketId=pd.MarketId AND m.IsActive=1
                  LEFT JOIN dbo.Mandai i ON i.CustomerId=pd.CustomerId
                    AND i.RecordType='CustomerIdentity' AND i.IsActive=1
                  LEFT JOIN dbo.Customers c ON c.CustomerId=pd.CustomerId
                  WHERE pd.MarketId=@MarketId
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1
                             FROM dbo.GaleOtaCustomerMaster gm
                             WHERE gm.IsActive=1 AND gm.SourceType='Gale'
                               AND gm.PTNNumber=i.PtnNumber
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))
                    AND (@Search=N'' OR pd.OtaGaleNo LIKE @Like OR i.PtnNumber LIKE @Like)
                  ORDER BY pd.OtaGaleNo,i.PtnNumber",
                new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId },
                new SqlParameter("@Search", SqlDbType.NVarChar, 50) { Value = search },
                new SqlParameter("@Like", SqlDbType.NVarChar, 102) { Value = "%" + search + "%" });
            grid.DataSource = properties;
            grid.DataBind();
            lblMessage.CssClass = "muted";
            lblMessage.Text = properties.Rows.Count == 0
                ? "No linked Gale properties were found. Existing owner details are not altered."
                : properties.Rows.Count + " Gale property record(s) found.";
        }

        protected void gvGaleProperties_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SelectGaleProperty" || !IsMasterDataAdministrator())
                return;
            int propertyId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out propertyId))
                return;
            int marketId;
            var marketList = (DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket");
            if (!int.TryParse(marketList.SelectedValue, out marketId))
                return;

            DataTable record = LoadGalePropertyRecord(propertyId, marketId);
            if (record.Rows.Count != 1)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "The selected Gale property is no longer available in this market.";
                return;
            }
            FillGalePropertyEditor(record.Rows[0]);
            lblMessage.CssClass = "success";
            lblMessage.Text = "Gale property loaded. Restricted bank details are visible only to the System Administrator.";
        }

        protected void btnSaveGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;

            int propertyId;
            int marketId;
            if (!int.TryParse(((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value, out propertyId) ||
                !int.TryParse(((DropDownList)pnlCustomers.FindControl("ddlGalePropertyMarket")).SelectedValue, out marketId))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Find and select a Gale property before saving.";
                return;
            }

            string gstStatus = ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue;
            bool? gstRegistered = gstStatus == "Yes" ? (bool?)true :
                gstStatus == "No" ? (bool?)false : null;
            string gstin = ((TextBox)pnlCustomers.FindControl("txtGaleGSTIN")).Text.Trim().ToUpperInvariant();
            string ownerMobile = ((TextBox)pnlCustomers.FindControl("txtOwnerMobileNumber")).Text.Trim();
            bool canManageSensitiveFields = Security.CanManageSensitivePropertyDetails();
            bool canViewSensitiveFields = Security.CanViewSensitivePropertyDetails();
            string accountNumber = canManageSensitiveFields
                ? ((TextBox)pnlCustomers.FindControl("txtGaleBankAccount")).Text.Trim() : "";
            string ifsc = canManageSensitiveFields
                ? ((TextBox)pnlCustomers.FindControl("txtGaleIFSC")).Text.Trim().ToUpperInvariant() : "";
            string rentType = ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue;
            string rentText = ((TextBox)pnlCustomers.FindControl("txtGaleRentAmount")).Text.Trim();
            decimal rentAmount = 0m;
            bool hasRentAmount = !string.IsNullOrWhiteSpace(rentText);

            var lengthLimits = new Dictionary<string, int>
            {
                { "txtGaleLocation", 200 }, { "txtGaleOwner", 150 },
                { "txtGaleOwnerAddress", 500 }, { "txtGaleAccountHolder", 150 },
                { "txtGaleBranch", 150 }, { "txtGaleOwnerPermanentLocation", 500 }
            };
            foreach (var limit in lengthLimits)
            {
                if (((TextBox)pnlCustomers.FindControl(limit.Key)).Text.Trim().Length > limit.Value)
                {
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "One or more Gale property fields exceed the supported length.";
                    return;
                }
            }
            if (!GalePropertyValidation.IsValidMobile(ownerMobile))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a valid 10-digit mobile number, or leave it blank.";
                return;
            }
            if ((gstRegistered == true && !GalePropertyValidation.IsValidGstin(gstin)) ||
                (gstRegistered != true && !string.IsNullOrWhiteSpace(gstin)))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = gstRegistered == true
                    ? "Enter a valid 15-character GSTIN for a GST-registered Gale owner."
                    : "GSTIN can be stored only when GST Registered is Yes.";
                return;
            }
            if (canManageSensitiveFields && !GalePropertyValidation.IsValidIfsc(ifsc))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a valid 11-character IFSC code, or leave it blank.";
                return;
            }
            if (canManageSensitiveFields && !GalePropertyValidation.IsValidBankAccountNumber(accountNumber))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a 6-18 digit bank account number, or leave it blank.";
                return;
            }
            if ((rentType != "" && rentType != "Monthly" && rentType != "Yearly") ||
                (rentType == "" && hasRentAmount) ||
                (rentType != "" && (!hasRentAmount ||
                 !decimal.TryParse(rentText, NumberStyles.Number, CultureInfo.InvariantCulture, out rentAmount) ||
                 rentAmount < 0m || rentAmount > 9999999999.99m ||
                 decimal.Round(rentAmount, 2) != rentAmount)))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select Monthly or Yearly rent and enter a non-negative amount, or leave both blank.";
                return;
            }
            if (rentType == "" && !hasRentAmount)
                rentAmount = 0m;

            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                bool committed = false;
                try
                {
                    if (!IsGalePropertyInMarket(connection, transaction, propertyId, marketId))
                        throw new InvalidOperationException("The selected Gale property is no longer available in this market.");

                    var before = ReadAuditRow(connection, transaction,
                        @"SELECT PropertyId,MarketId,OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,
                                 OwnerMobileNumber,GSTRegistered,
                                 CASE WHEN GSTIN IS NULL THEN 0 ELSE 1 END AS GSTINConfigured,
                                 RentType,RentAmount,
                                 CASE WHEN BankAccountNumber IS NULL THEN 0 ELSE 1 END AS BankAccountConfigured,
                                 CASE WHEN IFSCCode IS NULL THEN 0 ELSE 1 END AS IFSCConfigured
                          FROM dbo.PropertyDetails WHERE PropertyId=@Id", propertyId);
                    string sensitiveAssignments = canManageSensitiveFields
                        ? @"BankAccountNumber=@BankAccount,AccountHolderName=@AccountHolder,
                              IFSCCode=@IFSC,Branch=@Branch,OwnerPermanentLocation=@PermanentLocation,"
                        : "";
                    using (var update = new SqlCommand(
                        @"UPDATE dbo.PropertyDetails
                          SET GaleLocation=@GaleLocation,GaleOwner=@GaleOwner,OwnerAddress=@OwnerAddress,
                              OwnerMobileNumber=@Mobile,GSTRegistered=@GSTRegistered,GSTIN=@GSTIN,
                              " + sensitiveAssignments + @"RentType=@RentType,RentAmount=@RentAmount
                          WHERE PropertyId=@PropertyId AND MarketId=@MarketId",
                        connection, transaction))
                    {
                        update.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                        update.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                        AddTextParameter(update, "@GaleLocation",
                            ((TextBox)pnlCustomers.FindControl("txtGaleLocation")).Text, 200);
                        AddTextParameter(update, "@GaleOwner",
                            ((TextBox)pnlCustomers.FindControl("txtGaleOwner")).Text, 150);
                        AddTextParameter(update, "@OwnerAddress",
                            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerAddress")).Text, 500);
                        AddTextParameter(update, "@Mobile", ownerMobile, 10, SqlDbType.VarChar);
                        update.Parameters.Add("@GSTRegistered", SqlDbType.Bit).Value =
                            gstRegistered.HasValue ? (object)gstRegistered.Value : DBNull.Value;
                        AddTextParameter(update, "@GSTIN",
                            gstin, 15, SqlDbType.VarChar);
                        if (canManageSensitiveFields)
                        {
                            AddTextParameter(update, "@BankAccount",
                                accountNumber, 18, SqlDbType.VarChar);
                            AddTextParameter(update, "@AccountHolder",
                                ((TextBox)pnlCustomers.FindControl("txtGaleAccountHolder")).Text, 150);
                            AddTextParameter(update, "@IFSC", ifsc, 11, SqlDbType.VarChar);
                            AddTextParameter(update, "@Branch",
                                ((TextBox)pnlCustomers.FindControl("txtGaleBranch")).Text, 150);
                            AddTextParameter(update, "@PermanentLocation",
                                ((TextBox)pnlCustomers.FindControl("txtGaleOwnerPermanentLocation")).Text, 500);
                        }
                        AddTextParameter(update, "@RentType",
                            rentType, 10, SqlDbType.VarChar);
                        var rentParameter = update.Parameters.Add("@RentAmount", SqlDbType.Decimal);
                        rentParameter.Precision = 12;
                        rentParameter.Scale = 2;
                        rentParameter.Value = rentType == ""
                            ? (object)DBNull.Value : rentAmount;
                        if (update.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The Gale property was not updated.");
                    }
                    var after = ReadAuditRow(connection, transaction,
                        @"SELECT PropertyId,MarketId,OtaGaleNo,GaleLocation,GaleOwner,OwnerAddress,
                                 OwnerMobileNumber,GSTRegistered,
                                 CASE WHEN GSTIN IS NULL THEN 0 ELSE 1 END AS GSTINConfigured,
                                 RentType,RentAmount,
                                 CASE WHEN BankAccountNumber IS NULL THEN 0 ELSE 1 END AS BankAccountConfigured,
                                 CASE WHEN IFSCCode IS NULL THEN 0 ELSE 1 END AS IFSCConfigured
                          FROM dbo.PropertyDetails WHERE PropertyId=@Id", propertyId);
                    AuditLogger.Write(connection, transaction, Context, "UPDATE", "GaleProperty",
                        propertyId.ToString(CultureInfo.InvariantCulture),
                        canManageSensitiveFields
                            ? "Updated Gale owner, contact, GST, rent, and restricted bank master information."
                            : "Updated Gale owner, contact, GST, and rent master information; restricted bank data was unchanged.",
                        before, after, true, null);
                    transaction.Commit();
                    committed = true;
                }
                catch (Exception ex)
                {
                    if (!committed)
                        transaction.Rollback();
                    AuditLogger.Write(Context, "UPDATE_FAILED", "GaleProperty",
                        propertyId.ToString(CultureInfo.InvariantCulture),
                        "Gale property master update failed.", null, null, false,
                        "The property update transaction did not complete.");
                    lblMessage.CssClass = "error";
                    lblMessage.Text = ex.Message;
                    return;
                }
            }
            DataTable savedRecord = LoadGalePropertyRecord(propertyId, marketId);
            if (savedRecord.Rows.Count == 1)
                FillGalePropertyEditor(savedRecord.Rows[0]);
            BindGaleProperties();
            lblMessage.CssClass = "success";
            lblMessage.Text = "Gale property information saved.";
        }

        protected void btnClearGaleProperty_Click(object sender, EventArgs e)
        {
            if (!IsMasterDataAdministrator())
                return;
            ClearGalePropertyEditor();
            lblMessage.CssClass = "muted";
            lblMessage.Text = "Property edit form cleared.";
        }

        bool IsMasterDataAdministrator()
        {
            bool permitted = Security.CanManageMasterData();
            if (!permitted)
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "GaleProperty", null,
                    "Unauthorized attempt to manage Gale property information.",
                    null, null, false, "MasterData.Manage is required.");
                Response.StatusCode = 403;
                return false;
            }
            return true;
        }

        DataTable LoadGalePropertyRecord(int propertyId, int marketId)
        {
            return Database.Table(
                @"SELECT pd.PropertyId,pd.MarketId,pd.OtaGaleNo,pd.GaleLocation,pd.GaleOwner,
                         pd.OwnerAddress,pd.OwnerMobileNumber,pd.GSTRegistered,pd.GSTIN,
                         pd.BankAccountNumber,pd.AccountHolderName,pd.IFSCCode,pd.Branch,
                         pd.OwnerPermanentLocation,pd.RentType,pd.RentAmount
                  FROM dbo.PropertyDetails pd
                  INNER JOIN dbo.Markets m ON m.MarketId=pd.MarketId AND m.IsActive=1
                  WHERE pd.PropertyId=@PropertyId AND pd.MarketId=@MarketId
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1 FROM dbo.Mandai i
                             INNER JOIN dbo.GaleOtaCustomerMaster gm
                               ON gm.PTNNumber=i.PtnNumber AND gm.IsActive=1 AND gm.SourceType='Gale'
                             WHERE i.CustomerId=pd.CustomerId AND i.RecordType='CustomerIdentity'
                               AND i.IsActive=1
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))",
                new SqlParameter("@PropertyId", SqlDbType.Int) { Value = propertyId },
                new SqlParameter("@MarketId", SqlDbType.Int) { Value = marketId });
        }

        bool IsGalePropertyInMarket(SqlConnection connection, SqlTransaction transaction,
            int propertyId, int marketId)
        {
            using (var command = new SqlCommand(
                @"SELECT COUNT(*) FROM dbo.PropertyDetails pd WITH (UPDLOCK,HOLDLOCK)
                  WHERE pd.PropertyId=@PropertyId AND pd.MarketId=@MarketId
                    AND EXISTS (SELECT 1 FROM dbo.Markets m
                                WHERE m.MarketId=pd.MarketId AND m.IsActive=1)
                    AND (UPPER(COALESCE(pd.PropertyType,''))='GALE'
                         OR EXISTS (
                             SELECT 1 FROM dbo.Mandai i
                             INNER JOIN dbo.GaleOtaCustomerMaster gm
                               ON gm.PTNNumber=i.PtnNumber AND gm.IsActive=1 AND gm.SourceType='Gale'
                             WHERE i.CustomerId=pd.CustomerId AND i.RecordType='CustomerIdentity'
                               AND i.IsActive=1
                               AND (NULLIF(gm.GaleOtaNumber,N'') IS NULL
                                    OR gm.GaleOtaNumber=pd.OtaGaleNo)
                         ))",
                connection, transaction))
            {
                command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
                command.Parameters.Add("@MarketId", SqlDbType.Int).Value = marketId;
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        void FillGalePropertyEditor(DataRow row)
        {
            ((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value =
                Convert.ToString(row["PropertyId"], CultureInfo.InvariantCulture);
            ((TextBox)pnlCustomers.FindControl("txtGaleLocation")).Text = Convert.ToString(row["GaleLocation"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleOwner")).Text = Convert.ToString(row["GaleOwner"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerAddress")).Text = Convert.ToString(row["OwnerAddress"]);
            ((TextBox)pnlCustomers.FindControl("txtOwnerMobileNumber")).Text = Convert.ToString(row["OwnerMobileNumber"]);
            ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue =
                row["GSTRegistered"] == DBNull.Value ? "" :
                Convert.ToBoolean(row["GSTRegistered"]) ? "Yes" : "No";
            ((TextBox)pnlCustomers.FindControl("txtGaleGSTIN")).Text = Convert.ToString(row["GSTIN"]);
            bool canViewSensitiveFields = Security.CanViewSensitivePropertyDetails();
            ((TextBox)pnlCustomers.FindControl("txtGaleBankAccount")).Text = canViewSensitiveFields
                ? Convert.ToString(row["BankAccountNumber"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleAccountHolder")).Text = canViewSensitiveFields
                ? Convert.ToString(row["AccountHolderName"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleIFSC")).Text = canViewSensitiveFields
                ? Convert.ToString(row["IFSCCode"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleBranch")).Text = canViewSensitiveFields
                ? Convert.ToString(row["Branch"]) : "";
            ((TextBox)pnlCustomers.FindControl("txtGaleOwnerPermanentLocation")).Text = canViewSensitiveFields
                ? Convert.ToString(row["OwnerPermanentLocation"]) : "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue =
                row["RentType"] == DBNull.Value ? "" : Convert.ToString(row["RentType"]);
            ((TextBox)pnlCustomers.FindControl("txtGaleRentAmount")).Text =
                row["RentAmount"] == DBNull.Value ? "" :
                Convert.ToDecimal(row["RentAmount"]).ToString("0.00", CultureInfo.InvariantCulture);
        }

        void ClearGalePropertyEditor()
        {
            ((HiddenField)pnlCustomers.FindControl("hfGalePropertyId")).Value = "";
            foreach (string id in new[]
            {
                "txtGaleLocation","txtGaleOwner","txtGaleOwnerAddress","txtOwnerMobileNumber",
                "txtGaleGSTIN","txtGaleBankAccount","txtGaleAccountHolder","txtGaleIFSC",
                "txtGaleBranch","txtGaleOwnerPermanentLocation","txtGaleRentAmount"
            })
                ((TextBox)pnlCustomers.FindControl(id)).Text = "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleGSTRegistered")).SelectedValue = "";
            ((DropDownList)pnlCustomers.FindControl("ddlGaleRentType")).SelectedValue = "";
        }

        static void AddTextParameter(SqlCommand command, string name, string value,
            int size, SqlDbType type = SqlDbType.NVarChar)
        {
            command.Parameters.Add(name, type, size).Value =
                string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim();
        }

        protected void btnPreviewPeth_Click(object sender, EventArgs e)
        {
            ClearPethPreview();
            if (!fuPeth.HasFile)
            {
                lblMessage.Text = "Select a Peth .xlsx file.";
                return;
            }
            if (!HasXlsxExtension(fuPeth.PostedFile.FileName) || fuPeth.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewPeth(fuPeth.PostedFile.FileName, fuPeth.PostedFile.InputStream);
        }

        protected void btnImportInitialPeth_Click(object sender, EventArgs e)
        {
            ClearPethPreview();
            string path = Server.MapPath("~/Peth.xlsx");
            if (!File.Exists(path))
            {
                lblMessage.Text = "The supplied Peth.xlsx file is not available in the application folder.";
                return;
            }
            using (var stream = File.OpenRead(path))
                PreviewPeth("Peth.xlsx", stream);
        }

        void PreviewPeth(string fileName, Stream stream)
        {
            try
            {
                var preview = ExcelMasterService.PreviewPeth(stream);
                Session[PethPreviewSession] = preview;
                Session[PethPreviewFileNameSession] = Path.GetFileName(fileName);
                gvPethPreview.DataSource = preview.Rows;
                gvPethPreview.DataBind();
                lblPethPreview.CssClass = "success";
                lblPethPreview.Text = "Total: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Duplicates: " + preview.DuplicateCount +
                    " | Additions: " + preview.AddedCount +
                    " | Modifications: " + preview.ModifiedCount +
                    " | Unchanged: " + preview.UnchangedCount;
                btnCommitPeth.Visible = preview.ValidCount > 0;
                btnCancelPeth.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", "Peth", null,
                    "Peth Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Peth.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearPethPreview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", "Peth", null,
                    "Peth Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Peth.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read Peth Excel: " + ex.Message;
            }
        }

        void ClearPethPreview()
        {
            Session.Remove(PethPreviewSession);
            Session.Remove(PethPreviewFileNameSession);
            gvPethPreview.DataSource = null;
            gvPethPreview.DataBind();
            lblPethPreview.Text = "";
            btnCommitPeth.Visible = false;
            btnCancelPeth.Visible = false;
        }

        protected void btnCommitPeth_Click(object sender, EventArgs e)
        {
            var preview = Session[PethPreviewSession] as ExcelMasterService.PethPreview;
            if (preview == null)
            {
                lblMessage.Text = "Preview the Peth workbook again.";
                return;
            }

            int inserted = 0, updated = 0, unchanged = 0;
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var row in preview.Rows.Where(r => r.Valid))
                    {
                        var before = ReadPethAudit(connection, transaction, row.ExternalId.Value);
                        using (var command = new SqlCommand(
                            @"IF EXISTS (SELECT 1 FROM dbo.PethMaster WHERE ExternalPethId=@ExternalId)
                              BEGIN
                                  UPDATE dbo.PethMaster
                                  SET PethName=@En,PethNameMr=@Mr,PethNameEn=@En,UpdatedAt=SYSUTCDATETIME()
                                  WHERE ExternalPethId=@ExternalId;
                              END
                              ELSE
                              BEGIN
                                  INSERT INTO dbo.PethMaster(MarketId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive)
                                  VALUES(NULL,@ExternalId,@En,@Mr,@En,1);
                              END",
                            connection, transaction))
                        {
                            command.Parameters.Add("@ExternalId", SqlDbType.Int).Value = row.ExternalId.Value;
                            command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value = row.MarathiName;
                            command.Parameters.Add("@En", SqlDbType.NVarChar, 150).Value = row.EnglishName;
                            command.ExecuteNonQuery();
                        }

                        var after = ReadPethAudit(connection, transaction, row.ExternalId.Value);
                        if (before == null) inserted++;
                        else if (SameDictionary(before, after)) unchanged++;
                        else updated++;
                        AuditLogger.Write(connection, transaction, Context,
                            before == null ? "IMPORT_CREATE" : "IMPORT_UPDATE",
                            "Peth", row.ExternalId.Value.ToString(),
                            "Peth Excel import record applied.", before, after, true, null);
                    }

                    var report = new Dictionary<string, object>
                    {
                        { "masterType", "Peth" },
                        { "inserted", inserted },
                        { "updated", updated },
                        { "unchanged", unchanged },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    };
                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson)
                          VALUES('Peth',@FileName,@UserId,@Total,@Valid,@Invalid,@Duplicate,
                                 @Inserted,@Updated,@Unchanged,'Committed',@Report)",
                        connection, transaction))
                    {
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value =
                            SafeImportFileName(Convert.ToString(Session[PethPreviewFileNameSession]), "Peth.xlsx");
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Duplicate", SqlDbType.Int).Value = preview.DuplicateCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = inserted;
                        history.Parameters.Add("@Updated", SqlDbType.Int).Value = updated;
                        history.Parameters.Add("@Unchanged", SqlDbType.Int).Value = unchanged;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(report);
                        history.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                Session.Remove(PethPreviewSession);
                Session.Remove(PethPreviewFileNameSession);
                btnCommitPeth.Visible = false;
                btnCancelPeth.Visible = false;
                lblPethPreview.CssClass = "success";
                lblPethPreview.Text = "Imported. Added: " + inserted + ", updated: " + updated + ", unchanged: " + unchanged + ".";
                lblMessage.CssClass = "success";
                lblMessage.Text = "Peth master import completed.";
                LoadPeth();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "IMPORT_FAILED", "Peth", null,
                    "Peth Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(
                            Convert.ToString(Session[PethPreviewFileNameSession]), "Peth.xlsx") }
                    }, false, "Import transaction did not complete.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Peth import failed: " + ex.Message;
            }
        }

        protected void btnCancelPeth_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", "Peth", null,
                "Peth Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[PethPreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            Session.Remove(PethPreviewSession);
            Session.Remove(PethPreviewFileNameSession);
            gvPethPreview.DataSource = null;
            gvPethPreview.DataBind();
            lblPethPreview.Text = "";
            btnCommitPeth.Visible = false;
            btnCancelPeth.Visible = false;
        }

        protected void btnSavePeth_Click(object sender, EventArgs e)
        {
            int externalId;
            if (!int.TryParse(txtPethId.Text.Trim(), out externalId) || externalId <= 0 ||
                string.IsNullOrWhiteSpace(txtPethMr.Text) || string.IsNullOrWhiteSpace(txtPethEn.Text))
            {
                lblMessage.Text = "Enter a positive source ID and both Peth names.";
                return;
            }
            int pethId = string.IsNullOrEmpty(hfPethId.Value) ? 0 : Convert.ToInt32(hfPethId.Value);
            bool isNew = pethId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = pethId == 0 ? null : ReadPethAudit(connection, transaction, null, pethId);
                using (var check = new SqlCommand(
                    @"SELECT COUNT(*) FROM dbo.PethMaster
                      WHERE ExternalPethId=@ExternalId AND (@PethId=0 OR PethId<>@PethId)",
                    connection, transaction))
                {
                    check.Parameters.Add("@ExternalId", SqlDbType.Int).Value = externalId;
                    check.Parameters.Add("@PethId", SqlDbType.Int).Value = pethId;
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    {
                        transaction.Rollback();
                        lblMessage.CssClass = "error";
                        lblMessage.Text = "That Peth source ID is already in use.";
                        return;
                    }
                }
                using (var command = new SqlCommand(
                    pethId == 0
                        ? @"INSERT INTO dbo.PethMaster(MarketId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive)
                            VALUES(NULL,@ExternalId,@En,@Mr,@En,1); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.PethMaster
                            SET ExternalPethId=@ExternalId,PethName=@En,PethNameMr=@Mr,PethNameEn=@En,
                                UpdatedAt=SYSUTCDATETIME()
                            WHERE PethId=@PethId",
                    connection, transaction))
                {
                    command.Parameters.Add("@ExternalId", SqlDbType.Int).Value = externalId;
                    command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value = txtPethMr.Text.Trim();
                    command.Parameters.Add("@En", SqlDbType.NVarChar, 150).Value = txtPethEn.Text.Trim();
                    if (pethId == 0) pethId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@PethId", SqlDbType.Int).Value = pethId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadPethAudit(connection, transaction, null, pethId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    "Peth", pethId.ToString(), "Peth master record saved.", before, after, true, null);
                transaction.Commit();
            }
            hfPethId.Value = "";
            txtPethId.Text = "";
            txtPethMr.Text = "";
            txtPethEn.Text = "";
            lblMessage.CssClass = "success";
            lblMessage.Text = "Peth saved.";
            LoadPeth();
        }

        protected void btnSearchPeth_Click(object sender, EventArgs e) { LoadPeth(); }
        protected void ddlPethStatus_SelectedIndexChanged(object sender, EventArgs e) { LoadPeth(); }

        void LoadPeth()
        {
            string statusFilter = "";
            if (ddlPethStatus.SelectedValue == "Active") statusFilter = " AND IsActive=1";
            if (ddlPethStatus.SelectedValue == "Inactive") statusFilter = " AND IsActive=0";
            string search = txtPethSearch.Text.Trim();
            string sql = "SELECT PethId,ExternalPethId,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE 1=1" + statusFilter;
            var parameters = new List<SqlParameter>();
            if (!string.IsNullOrEmpty(search))
            {
                sql += " AND (PethNameMr LIKE @Search OR PethNameEn LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY ExternalPethId";
            BindPagedGrid(gvPeth, lblPethPageInfo, Database.Table(sql, parameters.ToArray()));
        }

        protected void gvPeth_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvPeth.PageIndex = e.NewPageIndex;
            LoadPeth();
        }

        protected void gvPeth_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditPeth" && e.CommandName != "TogglePeth") return;
            int pethId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditPeth")
            {
                var row = Database.Table(
                    "SELECT PethId,ExternalPethId,PethNameMr,PethNameEn FROM dbo.PethMaster WHERE PethId=@Id",
                    new SqlParameter("@Id", pethId)).Rows[0];
                hfPethId.Value = Convert.ToString(row["PethId"]);
                txtPethId.Text = Convert.ToString(row["ExternalPethId"]);
                txtPethMr.Text = Convert.ToString(row["PethNameMr"]);
                txtPethEn.Text = Convert.ToString(row["PethNameEn"]);
            }
            if (e.CommandName == "TogglePeth")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadPethAudit(connection, transaction, null, pethId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.PethMaster SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,
                          UpdatedAt=SYSUTCDATETIME() WHERE PethId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = pethId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadPethAudit(connection, transaction, null, pethId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Peth",
                        pethId.ToString(), "Peth active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadPeth();
            }
        }

        protected void btnExportPeth_Click(object sender, EventArgs e)
        {
            var provider = new PethDataProvider(Database.Table(
                "SELECT ExternalPethId,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster ORDER BY ExternalPethId"));
            byte[] data = ExcelMasterService.ExportPeth(provider);
            AuditLogger.Write(Context, "EXPORT", "Peth", null,
                "Peth master Excel export completed.", null,
                new Dictionary<string, object> { { "fileName", "Peth-Master.xlsx" } }, true, null);
            Download(data, "Peth-Master.xlsx");
        }

        protected void btnPreviewCustomer_Click(object sender, EventArgs e)
        {
            ClearCustomerPreview();
            if (!fuCustomer.HasFile)
            {
                lblMessage.Text = "Select a customer .xlsx file.";
                return;
            }
            if (!HasXlsxExtension(fuCustomer.PostedFile.FileName) || fuCustomer.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewCustomer(fuCustomer.PostedFile.FileName, fuCustomer.PostedFile.InputStream);
        }

        protected void btnImportInitialCustomer_Click(object sender, EventArgs e)
        {
            ClearCustomerPreview();
            string path = Server.MapPath("~/Mandai Ota & Gale Data.xlsx");
            if (!File.Exists(path))
            {
                lblMessage.Text = "The supplied customer workbook is not available.";
                return;
            }
            using (var stream = File.OpenRead(path))
                PreviewCustomer("Mandai Ota & Gale Data.xlsx", stream);
        }

        void PreviewCustomer(string fileName, Stream stream)
        {
            try
            {
                var preview = ExcelMasterService.PreviewCustomers(stream, ddlSection.SelectedValue);
                Session[CustomerPreviewSession] = preview;
                Session[CustomerPreviewFileNameSession] = Path.GetFileName(fileName);
                gvCustomerPreview.DataSource = preview.Rows;
                gvCustomerPreview.DataBind();
                lblCustomerPreview.Text = "Total: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Duplicates: " + preview.DuplicateCount +
                    " | Review: " + preview.ReviewCount;
                btnCommitCustomer.Visible = preview.ValidCount > 0;
                btnCancelCustomer.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", ddlSection.SelectedValue, null,
                    ddlSection.SelectedValue + " customer Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Customer-Master.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "duplicate", preview.DuplicateCount }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearCustomerPreview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", ddlSection.SelectedValue, null,
                    ddlSection.SelectedValue + " customer Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Customer-Master.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read customer Excel: " + ex.Message;
            }
        }

        void ClearCustomerPreview()
        {
            Session.Remove(CustomerPreviewSession);
            Session.Remove(CustomerPreviewFileNameSession);
            gvCustomerPreview.DataSource = null;
            gvCustomerPreview.DataBind();
            lblCustomerPreview.Text = "";
            btnCommitCustomer.Visible = false;
            btnCancelCustomer.Visible = false;
        }

        protected void btnPreviewMarket2_Click(object sender, EventArgs e)
        {
            ClearMarket2Preview();
            if (!fuMarket2.HasFile)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a Market-2 .xlsx workbook.";
                return;
            }
            if (!HasXlsxExtension(fuMarket2.PostedFile.FileName) || fuMarket2.PostedFile.ContentLength == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Select a non-empty .xlsx workbook.";
                return;
            }
            PreviewMarket2(fuMarket2.PostedFile.FileName, fuMarket2.PostedFile.InputStream);
        }

        void PreviewMarket2(string fileName, Stream stream)
        {
            try
            {
                byte[] sourceHash;
                using (var sha256 = SHA256.Create())
                    sourceHash = sha256.ComputeHash(stream);
                if (stream.CanSeek) stream.Position = 0;

                var preview = ExcelMasterService.PreviewMarket2(stream);
                EnrichMarket2Preview(preview);
                Session[Market2PreviewSession] = preview;
                Session[Market2PreviewFileNameSession] = Path.GetFileName(fileName);
                Session[Market2SourceHashSession] = sourceHash;

                var previewRows = preview.Rows
                    .Where(row => !string.IsNullOrWhiteSpace(row.Warnings))
                    .Concat(preview.Rows.Where(row => string.IsNullOrWhiteSpace(row.Warnings)).Take(20))
                    .GroupBy(row => row.SourceSheet + ":" + row.ExcelRow)
                    .Select(group => group.First())
                    .ToList();
                gvMarket2Preview.DataSource = previewRows;
                gvMarket2Preview.DataBind();
                lblMarket2Preview.CssClass = "success";
                lblMarket2Preview.Text = "Workbook hash: " + BitConverter.ToString(sourceHash).Replace("-", "") +
                    " | Total records: " + preview.TotalCount +
                    " | Valid: " + preview.ValidCount +
                    " | Invalid: " + preview.InvalidCount +
                    " | Typed Gale/Ota/Khulijaga: " + preview.TypedCount +
                    " | Raw/legacy rows: " + preview.RawCount +
                    " | Rows with amount review notes: " + preview.WarningCount +
                    " | Exact Mandai customer matches: " + preview.MandaiMatchedCount +
                    " | Ambiguous Mandai matches: " + preview.MandaiAmbiguousCount +
                    ". Preview shows rows with warnings plus up to 20 other records. Repeated identifiers are retained by source sheet and Excel row; they are not merged.";
                btnCommitMarket2.Visible = preview.ValidCount > 0;
                btnCancelMarket2.Visible = true;
                AuditLogger.Write(Context, "IMPORT_PREVIEW", "Market2", null,
                    "Market-2 Excel import preview created.",
                    null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Market-2-04-11-2025.xlsx") },
                        { "total", preview.TotalCount },
                        { "valid", preview.ValidCount },
                        { "invalid", preview.InvalidCount },
                        { "typed", preview.TypedCount },
                        { "raw", preview.RawCount },
                        { "warnings", preview.WarningCount },
                        { "sourceHash", BitConverter.ToString(sourceHash).Replace("-", "") }
                    }, true, null);
            }
            catch (Exception ex)
            {
                ClearMarket2Preview();
                AuditLogger.Write(Context, "IMPORT_PREVIEW_FAILED", "Market2", null,
                    "Market-2 Excel import preview failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(fileName, "Market-2-04-11-2025.xlsx") }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not read Market-2 Excel: " + ex.Message;
            }
        }

        static void EnrichMarket2Preview(ExcelMasterService.Market2Preview preview)
        {
            var customers = Database.Table(
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,
                         FirstNameMr,MiddleNameMr,LastNameMr,BusinessType
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType IN ('Gale','Ota')");
            var customerGroups = customers.Rows.Cast<DataRow>()
                .Where(row => !string.IsNullOrWhiteSpace(Convert.ToString(row["PTNNumber"])))
                .Where(row => Convert.ToString(row["SourceType"]) != "Ota" ||
                              !string.IsNullOrWhiteSpace(Convert.ToString(row["GaleOtaNumber"])))
                .GroupBy(row => Market2MatchKey(
                    Convert.ToString(row["SourceType"]),
                    Convert.ToString(row["PTNNumber"]),
                    Convert.ToString(row["GaleOtaNumber"])),
                    StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.ToList(),
                    StringComparer.OrdinalIgnoreCase);

            foreach (var record in preview.Rows)
            {
                if (record.RecordKind != "Gale" && record.RecordKind != "Ota")
                {
                    record.MandaiMatchStatus = "Not applicable";
                    continue;
                }
                if (string.IsNullOrWhiteSpace(record.PTNNumber))
                {
                    record.MandaiMatchStatus = "Missing PTN";
                    continue;
                }
                if (record.RecordKind == "Ota" && string.IsNullOrWhiteSpace(record.GalaOteNumber))
                {
                    record.MandaiMatchStatus = "Missing Ota number";
                    continue;
                }

                List<DataRow> matches;
                string key = Market2MatchKey(record.RecordKind, record.PTNNumber, record.GalaOteNumber);
                if (!customerGroups.TryGetValue(key, out matches))
                {
                    record.MandaiMatchStatus = "No exact match";
                    continue;
                }
                if (matches.Count != 1)
                {
                    record.MandaiMatchStatus = "Ambiguous match";
                    continue;
                }

                DataRow customer = matches[0];
                record.MatchedCustomerMasterId = Convert.ToInt32(customer["CustomerMasterId"]);
                record.MatchedFirstNameMr = Convert.ToString(customer["FirstNameMr"]);
                record.MatchedMiddleNameMr = Convert.ToString(customer["MiddleNameMr"]);
                record.MatchedLastNameMr = Convert.ToString(customer["LastNameMr"]);
                record.MatchedBusinessType = Convert.ToString(customer["BusinessType"]);
                record.MandaiMatchStatus = "Matched";
            }
        }

        static string Market2MatchKey(string sourceType, string ptnNumber, string galaOteNumber)
        {
            return sourceType + "\u001f" + (ptnNumber ?? "").Trim() + "\u001f" +
                (sourceType == "Ota" ? (galaOteNumber ?? "").Trim() : "");
        }

        void ClearMarket2Preview()
        {
            Session.Remove(Market2PreviewSession);
            Session.Remove(Market2PreviewFileNameSession);
            Session.Remove(Market2SourceHashSession);
            gvMarket2Preview.DataSource = null;
            gvMarket2Preview.DataBind();
            lblMarket2Preview.Text = "";
            btnCommitMarket2.Visible = false;
            btnCancelMarket2.Visible = false;
        }

        protected void btnCommitMarket2_Click(object sender, EventArgs e)
        {
            var preview = Session[Market2PreviewSession] as ExcelMasterService.Market2Preview;
            var sourceHash = Session[Market2SourceHashSession] as byte[];
            if (preview == null || sourceHash == null || sourceHash.Length != 32 || preview.ValidCount == 0)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Preview the Market-2 workbook again before importing.";
                return;
            }

            long importId = 0;
            Guid batchId = Guid.NewGuid();
            string fileName = SafeImportFileName(
                Convert.ToString(Session[Market2PreviewFileNameSession]), "Market-2-04-11-2025.xlsx");
            string sourceHashHex = BitConverter.ToString(sourceHash).Replace("-", "");
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var duplicateCheck = new SqlCommand(
                        @"SELECT COUNT(*) FROM dbo.MasterImportHistory
                          WHERE MasterType='Market2' AND Status='Committed' AND SourceHash=@Hash",
                        connection, transaction))
                    {
                        duplicateCheck.Parameters.Add("@Hash", SqlDbType.Binary, 32).Value = sourceHash;
                        if (Convert.ToInt32(duplicateCheck.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("This exact workbook has already been imported.");
                    }

                    using (var batch = new SqlCommand(
                        @"INSERT INTO dbo.ExcelImportBatch
                          (BatchId,FileName,ImportedBy,Status,TotalRows,ValidRows,InvalidRows,ImportedRows,CompletedAt)
                          VALUES(@BatchId,@FileName,@UserId,'Imported',@Total,@Valid,@Invalid,@Imported,SYSUTCDATETIME())",
                        connection, transaction))
                    {
                        batch.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                        batch.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value = fileName;
                        batch.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        batch.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        batch.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        batch.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        batch.Parameters.Add("@Imported", SqlDbType.Int).Value = preview.ValidCount;
                        batch.ExecuteNonQuery();
                    }

                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson,SourceHash,BatchId)
                          VALUES('Market2',@FileName,@UserId,@Total,@Valid,@Invalid,0,
                                 @Inserted,0,0,'Committed',@Report,@Hash,@BatchId);
                          SELECT CAST(SCOPE_IDENTITY() AS BIGINT);",
                        connection, transaction))
                    {
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value = fileName;
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(
                                new Dictionary<string, object>
                                {
                                    { "masterType", "Market2" },
                                    { "typedRecords", preview.TypedCount },
                                    { "rawRecords", preview.RawCount },
                                    { "warningRecords", preview.WarningCount },
                                    { "sourceHash", sourceHashHex }
                                });
                        history.Parameters.Add("@Hash", SqlDbType.Binary, 32).Value = sourceHash;
                        history.Parameters.Add("@BatchId", SqlDbType.UniqueIdentifier).Value = batchId;
                        importId = Convert.ToInt64(history.ExecuteScalar());
                    }

                    using (var bulkCopy = new SqlBulkCopy(
                        connection, SqlBulkCopyOptions.CheckConstraints, transaction))
                    using (var records = BuildMarket2StagingDataTable(batchId, preview.Rows))
                    {
                        bulkCopy.DestinationTableName = "dbo.ExcelImportStaging";
                        foreach (DataColumn column in records.Columns)
                            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                        bulkCopy.WriteToServer(records);
                    }

                    AuditLogger.Write(connection, transaction, Context, "IMPORT_CREATE",
                        "Market2", importId.ToString(),
                        "Market-2 Excel source records imported without changing receipt calculations.",
                        null,
                        new Dictionary<string, object>
                        {
                            { "importId", importId },
                            { "fileName", fileName },
                            { "recordCount", preview.ValidCount },
                            { "sourceHash", sourceHashHex }
                        }, true, null);
                    transaction.Commit();
                }

                ClearMarket2Preview();
                lblMarket2Preview.CssClass = "success";
                lblMarket2Preview.Text = "Imported " + preview.ValidCount + " source rows (Import ID " +
                    importId + "). Existing imports and receipt calculations were not changed.";
                lblMessage.CssClass = "success";
                lblMessage.Text = "Market-2 backend data import completed.";
                gvMarket2Records.PageIndex = 0;
                LoadMarket2Records();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "IMPORT_FAILED", "Market2", importId == 0 ? null : importId.ToString(),
                    "Market-2 Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", fileName },
                        { "sourceHash", sourceHashHex }
                    }, false, ex.Message);
                lblMessage.CssClass = "error";
                lblMessage.Text = "Market-2 import failed: " + ex.Message;
            }
        }

        static DataTable BuildMarket2StagingDataTable(Guid batchId,
            IEnumerable<ExcelMasterService.Market2PreviewRow> rows)
        {
            var table = new DataTable();
            table.Columns.Add("BatchId", typeof(Guid));
            table.Columns.Add("WorksheetName", typeof(string));
            table.Columns.Add("WorksheetRow", typeof(int));
            table.Columns.Add("RecordJson", typeof(string));
            table.Columns.Add("IsValid", typeof(bool));
            table.Columns.Add("IsImported", typeof(bool));
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();

            foreach (var row in rows)
            {
                object rawData = string.IsNullOrWhiteSpace(row.RawDataJson)
                    ? null
                    : serializer.DeserializeObject(row.RawDataJson);
                var record = new Dictionary<string, object>
                {
                    { "RecordKind", row.RecordKind },
                    { "SourceId", row.SourceId },
                    { "SrNo", row.SrNo },
                    { "MandaiCode", row.MandaiCode },
                    { "GalaOteNumber", row.GalaOteNumber },
                    { "PTNNumber", row.PTNNumber },
                    { "FirstNameMr", row.FirstNameMr },
                    { "MiddleNameMr", row.MiddleNameMr },
                    { "LastNameMr", row.LastNameMr },
                    { "BusinessType", row.BusinessType },
                    { "MonthlyRent", row.MonthlyRent },
                    { "PreviousRent", row.PreviousRent },
                    { "PreviousCst", row.PreviousCst },
                    { "PreviousGst", row.PreviousGst },
                    { "PreviousParvanaFee", row.PreviousParvanaFee },
                    { "PreviousSevakar", row.PreviousSevakar },
                    { "PreviousTotal", row.PreviousTotal },
                    { "CurrentRent", row.CurrentRent },
                    { "CurrentCst", row.CurrentCst },
                    { "CurrentGst", row.CurrentGst },
                    { "CurrentParvanaFee", row.CurrentParvanaFee },
                    { "CurrentSevakar", row.CurrentSevakar },
                    { "CurrentTotal", row.CurrentTotal },
                    { "GalaArea", row.GalaArea },
                    { "GalaAreaUnit", row.GalaAreaUnit },
                    { "RawDataJson", rawData },
                    { "Warnings", row.Warnings }
                };
                table.Rows.Add(
                    batchId, row.SourceSheet, row.ExcelRow, serializer.Serialize(record),
                    row.Valid, row.Valid);
            }
            return table;
        }

        static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        protected void btnCancelMarket2_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", "Market2", null,
                "Market-2 Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[Market2PreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            ClearMarket2Preview();
        }

        protected void btnCommitCustomer_Click(object sender, EventArgs e)
        {
            var preview = Session[CustomerPreviewSession] as ExcelMasterService.CustomerPreview;
            if (preview == null)
            {
                lblMessage.Text = "Preview the customer workbook again.";
                return;
            }
            int inserted = 0, updated = 0, unchanged = 0;
            string sourceType = preview.Rows.Count == 0
                ? ddlSection.SelectedValue
                : preview.Rows[0].SourceType;
            try
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var row in preview.Rows.Where(r => r.Valid))
                    {
                        int customerId = 0;
                        using (var find = new SqlCommand(
                            @"SELECT TOP 1 CustomerMasterId
                              FROM dbo.GaleOtaCustomerMaster
                              WHERE SourceType=@Source AND
                                ((@Source='Ota' AND @GalaNo IS NOT NULL AND GaleOtaNumber=@GalaNo)
                                 OR (@Source='Gale' AND @PTN IS NOT NULL AND PTNNumber=@PTN))
                              ORDER BY CustomerMasterId",
                            connection, transaction))
                        {
                            find.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = sourceType;
                            find.Parameters.Add("@GalaNo", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.GaleOtaNumber) ?? DBNull.Value;
                            find.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.PTNNumber) ?? DBNull.Value;
                            object found = find.ExecuteScalar();
                            if (found != null) customerId = Convert.ToInt32(found);
                        }

                        var before = customerId == 0 ? null : ReadCustomerAudit(connection, transaction, customerId);
                        using (var command = new SqlCommand(
                            customerId == 0
                                ? @"INSERT INTO dbo.GaleOtaCustomerMaster
                                   (SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive)
                                   VALUES(@Source,@PTN,@Gala,@First,@Middle,@Last,@Business,1);
                                   SELECT CAST(SCOPE_IDENTITY() AS INT);"
                                : @"UPDATE dbo.GaleOtaCustomerMaster
                                   SET PTNNumber=@PTN,GaleOtaNumber=@Gala,FirstNameMr=@First,
                                       MiddleNameMr=@Middle,LastNameMr=@Last,BusinessType=@Business,
                                       UpdatedAt=SYSUTCDATETIME()
                                   WHERE CustomerMasterId=@Id",
                            connection, transaction))
                        {
                            command.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = sourceType;
                            command.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.PTNNumber) ?? DBNull.Value;
                            command.Parameters.Add("@Gala", SqlDbType.NVarChar, 30).Value =
                                (object)DbText(row.GaleOtaNumber) ?? DBNull.Value;
                            command.Parameters.Add("@First", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.FirstNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Middle", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.MiddleNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Last", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.LastNameMr) ?? DBNull.Value;
                            command.Parameters.Add("@Business", SqlDbType.NVarChar, 150).Value =
                                (object)DbText(row.BusinessType) ?? DBNull.Value;
                            if (customerId == 0) customerId = Convert.ToInt32(command.ExecuteScalar());
                            else
                            {
                                command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                                command.ExecuteNonQuery();
                            }
                        }

                        var after = ReadCustomerAudit(connection, transaction, customerId);
                        if (before == null) inserted++;
                        else if (SameDictionary(before, after)) unchanged++;
                        else updated++;
                        AuditLogger.Write(connection, transaction, Context,
                            before == null ? "IMPORT_CREATE" : "IMPORT_UPDATE",
                            sourceType + "Customer", customerId.ToString(),
                            sourceType + " customer Excel import record applied.", before, after, true, null);
                    }

                    using (var history = new SqlCommand(
                        @"INSERT INTO dbo.MasterImportHistory
                          (MasterType,FileName,ImportedBy,TotalCount,ValidCount,InvalidCount,DuplicateCount,
                           InsertedCount,UpdatedCount,UnchangedCount,Status,ReportJson)
                          VALUES(@MasterType,@FileName,@UserId,@Total,@Valid,@Invalid,@Duplicate,
                                 @Inserted,@Updated,@Unchanged,'Committed',@Report)",
                        connection, transaction))
                    {
                        history.Parameters.Add("@MasterType", SqlDbType.VarChar, 20).Value = sourceType;
                        history.Parameters.Add("@FileName", SqlDbType.NVarChar, 260).Value =
                            SafeImportFileName(Convert.ToString(Session[CustomerPreviewFileNameSession]),
                                "Mandai Ota & Gale Data.xlsx");
                        history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                        history.Parameters.Add("@Total", SqlDbType.Int).Value = preview.TotalCount;
                        history.Parameters.Add("@Valid", SqlDbType.Int).Value = preview.ValidCount;
                        history.Parameters.Add("@Invalid", SqlDbType.Int).Value = preview.InvalidCount;
                        history.Parameters.Add("@Duplicate", SqlDbType.Int).Value = preview.DuplicateCount;
                        history.Parameters.Add("@Inserted", SqlDbType.Int).Value = inserted;
                        history.Parameters.Add("@Updated", SqlDbType.Int).Value = updated;
                        history.Parameters.Add("@Unchanged", SqlDbType.Int).Value = unchanged;
                        history.Parameters.Add("@Report", SqlDbType.NVarChar, -1).Value =
                            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(
                                new Dictionary<string, object>
                                {
                                    { "masterType", sourceType },
                                    { "inserted", inserted },
                                    { "updated", updated },
                                    { "unchanged", unchanged },
                                    { "invalid", preview.InvalidCount },
                                    { "duplicate", preview.DuplicateCount },
                                    { "review", preview.ReviewCount }
                                });
                        history.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                ClearCustomerPreview();
                lblCustomerPreview.Text = "Imported " + sourceType + ". Added: " + inserted +
                    ", updated: " + updated + ", unchanged: " + unchanged + ".";
                lblMessage.CssClass = "success";
                lblMessage.Text = sourceType + " customer master import completed.";
                LoadCustomers();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "IMPORT_FAILED", sourceType + "Customer", null,
                    sourceType + " customer Excel import failed.", null,
                    new Dictionary<string, object>
                    {
                        { "fileName", SafeImportFileName(
                            Convert.ToString(Session[CustomerPreviewFileNameSession]),
                            "Mandai Ota & Gale Data.xlsx") }
                    }, false,
                    "Import transaction did not complete.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Customer import failed: " + ex.Message;
            }
        }

        protected void btnCancelCustomer_Click(object sender, EventArgs e)
        {
            AuditLogger.Write(Context, "IMPORT_CANCELLED", ddlSection.SelectedValue + "Customer", null,
                "Customer Excel import preview was cancelled.", null,
                new Dictionary<string, object>
                {
                    { "fileName", Convert.ToString(Session[CustomerPreviewFileNameSession]) },
                    { "result", "Cancelled" }
                }, true, null);
            ClearCustomerPreview();
        }

        protected void btnSaveCustomer_Click(object sender, EventArgs e)
        {
            string source = ddlSection.SelectedValue;
            if ((source != "Gale" && source != "Ota") ||
                new[] { txtCustomerPtn.Text,
                    source == "Ota" ? txtCustomerGalaNo.Text : "",
                    txtCustomerFirst.Text,
                    txtCustomerMiddle.Text, txtCustomerLast.Text, txtCustomerBusiness.Text }
                    .All(string.IsNullOrWhiteSpace))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter at least one customer master value.";
                return;
            }
            int customerId = string.IsNullOrEmpty(hfCustomerId.Value) ? 0 : Convert.ToInt32(hfCustomerId.Value);
            bool isNew = customerId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = customerId == 0 ? null : ReadCustomerAudit(connection, transaction, customerId);
                if (customerId != 0 &&
                    (before == null || !string.Equals(
                        Convert.ToString(before["SourceType"]), source, StringComparison.OrdinalIgnoreCase)))
                {
                    transaction.Rollback();
                    lblMessage.CssClass = "error";
                    lblMessage.Text = "Reload the customer from its matching Gale or Ota master before editing.";
                    return;
                }
                string identifier = source == "Ota" ? DbText(txtCustomerGalaNo.Text) : DbText(txtCustomerPtn.Text);
                if (identifier != null)
                {
                    string identifierColumn = source == "Ota" ? "GaleOtaNumber" : "PTNNumber";
                    using (var check = new SqlCommand(
                        @"SELECT COUNT(*) FROM dbo.GaleOtaCustomerMaster
                          WHERE SourceType=@Source AND " + identifierColumn + @"=@Identifier
                            AND (@Id=0 OR CustomerMasterId<>@Id)",
                        connection, transaction))
                    {
                        check.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = source;
                        check.Parameters.Add("@Identifier", SqlDbType.NVarChar, 30).Value = identifier;
                        check.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        {
                            transaction.Rollback();
                            lblMessage.CssClass = "error";
                            lblMessage.Text = "That customer identification number is already in use.";
                            return;
                        }
                    }
                }
                using (var command = new SqlCommand(
                    customerId == 0
                        ? @"INSERT INTO dbo.GaleOtaCustomerMaster
                           (SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive)
                           VALUES(@Source,@PTN,@Gala,@First,@Middle,@Last,@Business,1);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.GaleOtaCustomerMaster
                           SET PTNNumber=@PTN,GaleOtaNumber=@Gala,FirstNameMr=@First,
                               MiddleNameMr=@Middle,LastNameMr=@Last,BusinessType=@Business,
                               UpdatedAt=SYSUTCDATETIME() WHERE CustomerMasterId=@Id",
                    connection, transaction))
                {
                    command.Parameters.Add("@Source", SqlDbType.VarChar, 10).Value = source;
                    command.Parameters.Add("@PTN", SqlDbType.NVarChar, 30).Value =
                        (object)DbText(txtCustomerPtn.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Gala", SqlDbType.NVarChar, 30).Value =
                        source == "Ota" ? (object)DbText(txtCustomerGalaNo.Text) ?? DBNull.Value : DBNull.Value;
                    command.Parameters.Add("@First", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerFirst.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Middle", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerMiddle.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Last", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerLast.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Business", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtCustomerBusiness.Text) ?? DBNull.Value;
                    if (customerId == 0) customerId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadCustomerAudit(connection, transaction, customerId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    source + "Customer", customerId.ToString(), source + " customer master record saved.",
                    before, after, true, null);
                transaction.Commit();
            }
            ClearCustomerFields();
            lblMessage.CssClass = "success";
            lblMessage.Text = "Customer saved.";
            LoadCustomers();
        }

        protected void btnSearchCustomer_Click(object sender, EventArgs e)
        {
            gvCustomers.PageIndex = 0;
            LoadCustomers();
        }

        protected void ddlCustomerStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            gvCustomers.PageIndex = 0;
            LoadCustomers();
        }

        void LoadCustomers()
        {
            string source = ddlSection.SelectedValue;
            if (source != "Gale" && source != "Ota") source = "Gale";
            string sql =
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,
                         BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType=@Source";
            var parameters = new List<SqlParameter>();
            parameters.Add(new SqlParameter("@Source", source));
            if (ddlCustomerStatus.SelectedValue == "Active") sql += " AND IsActive=1";
            if (ddlCustomerStatus.SelectedValue == "Inactive") sql += " AND IsActive=0";
            string search = txtCustomerSearch.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += @" AND (PTNNumber LIKE @Search OR GaleOtaNumber LIKE @Search
                              OR FirstNameMr LIKE @Search OR MiddleNameMr LIKE @Search
                              OR LastNameMr LIKE @Search OR BusinessType LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY CustomerMasterId";
            BindPagedGrid(gvCustomers, lblCustomerPageInfo, Database.Table(sql, parameters.ToArray()));
        }

        protected void gvCustomers_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCustomers.PageIndex = e.NewPageIndex;
            LoadCustomers();
        }

        protected void gvCustomers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditCustomer" && e.CommandName != "ToggleCustomer") return;
            int customerId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditCustomer")
            {
                var row = Database.Table(
                    @"SELECT * FROM dbo.GaleOtaCustomerMaster WHERE CustomerMasterId=@Id",
                    new SqlParameter("@Id", customerId)).Rows[0];
                hfCustomerId.Value = Convert.ToString(row["CustomerMasterId"]);
                txtCustomerPtn.Text = Convert.ToString(row["PTNNumber"]);
                txtCustomerGalaNo.Text = Convert.ToString(row["GaleOtaNumber"]);
                txtCustomerFirst.Text = Convert.ToString(row["FirstNameMr"]);
                txtCustomerMiddle.Text = Convert.ToString(row["MiddleNameMr"]);
                txtCustomerLast.Text = Convert.ToString(row["LastNameMr"]);
                txtCustomerBusiness.Text = Convert.ToString(row["BusinessType"]);
            }
            if (e.CommandName == "ToggleCustomer")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadCustomerAudit(connection, transaction, customerId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.GaleOtaCustomerMaster
                          SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,UpdatedAt=SYSUTCDATETIME()
                          WHERE CustomerMasterId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = customerId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadCustomerAudit(connection, transaction, customerId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE",
                        ddlSection.SelectedValue + "Customer", customerId.ToString(),
                        "Customer active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadCustomers();
            }
        }

        protected void btnExportCustomer_Click(object sender, EventArgs e)
        {
            string source = ddlSection.SelectedValue;
            var table = Database.Table(
                @"SELECT PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,LastNameMr,BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE SourceType=@Source ORDER BY CustomerMasterId",
                new SqlParameter("@Source", source));
            var provider = new CustomerDataProvider(table);
            byte[] data = ExcelMasterService.ExportCustomers(provider, source);
            string fileName = source + "-Customer-Master.xlsx";
            AuditLogger.Write(Context, "EXPORT", source + "Customer", null,
                source + " customer master Excel export completed.", null,
                new Dictionary<string, object> { { "fileName", fileName } }, true, null);
            Download(data, fileName);
        }

        protected void btnSearchMarket2_Click(object sender, EventArgs e)
        {
            gvMarket2Records.PageIndex = 0;
            LoadMarket2Records();
        }

        protected void gvMarket2Records_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvMarket2Records.PageIndex = e.NewPageIndex;
            LoadMarket2Records();
        }

        void LoadMarket2Records()
        {
            string sql = Market2RowsCte +
                @"SELECT r.SourceSheet,r.ExcelRowNumber,r.RecordKind,r.MandaiCode,r.GalaOteNumber,
                         r.PTNNumber,r.FirstNameMr,r.BusinessType,r.PreviousTotal,r.CurrentTotal,r.GalaArea,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota') THEN 'Not applicable'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota number'
                              WHEN matches.MatchCount=0 THEN 'No exact match'
                              WHEN matches.MatchCount=1 THEN 'Matched'
                              ELSE 'Ambiguous match' END AS MandaiMatchStatus,
                         mandai.FirstNameMr AS MatchedFirstNameMr,
                         mandai.BusinessType AS MatchedBusinessType
                  FROM Market2Rows r
                  OUTER APPLY (
                      SELECT COUNT(*) AS MatchCount, MIN(c.CustomerMasterId) AS CustomerMasterId
                      FROM dbo.GaleOtaCustomerMaster c
                      WHERE (r.RecordKind='Gale' AND c.SourceType='Gale'
                             AND NULLIF(r.PTNNumber,'') IS NOT NULL AND c.PTNNumber=r.PTNNumber)
                         OR (r.RecordKind='Ota' AND c.SourceType='Ota'
                             AND NULLIF(r.PTNNumber,'') IS NOT NULL
                             AND NULLIF(r.GalaOteNumber,'') IS NOT NULL
                             AND c.PTNNumber=r.PTNNumber AND c.GaleOtaNumber=r.GalaOteNumber)
                  ) matches
                  LEFT JOIN dbo.GaleOtaCustomerMaster mandai
                    ON mandai.CustomerMasterId=matches.CustomerMasterId AND matches.MatchCount=1
                  WHERE r.ImportId=(SELECT TOP 1 ImportId FROM dbo.MasterImportHistory
                                    WHERE MasterType='Market2' AND Status='Committed'
                                    ORDER BY ImportId DESC)";
            var parameters = new List<SqlParameter>();
            string search = txtMarket2Search.Text.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                sql += @" AND (r.SourceSheet LIKE @Search OR r.RecordKind LIKE @Search
                              OR r.MandaiCode LIKE @Search OR r.GalaOteNumber LIKE @Search
                              OR r.PTNNumber LIKE @Search OR r.FirstNameMr LIKE @Search
                              OR r.MiddleNameMr LIKE @Search OR r.LastNameMr LIKE @Search
                              OR r.BusinessType LIKE @Search OR r.RawDataJson LIKE @Search
                              OR mandai.FirstNameMr LIKE @Search OR mandai.MiddleNameMr LIKE @Search
                              OR mandai.LastNameMr LIKE @Search OR mandai.BusinessType LIKE @Search)";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY r.SourceSheet,r.ExcelRowNumber";
            BindPagedGrid(gvMarket2Records, lblMarket2PageInfo,
                Database.Table(sql, parameters.ToArray()));
        }

        protected void btnExportMarket2_Click(object sender, EventArgs e)
        {
            var table = Database.Table(
                Market2RowsCte +
                @"SELECT r.ImportId,r.SourceSheet,r.ExcelRowNumber,r.RecordKind,r.SourceId,r.SrNo,r.MandaiCode,
                         r.GalaOteNumber,r.PTNNumber,r.FirstNameMr,r.MiddleNameMr,r.LastNameMr,r.BusinessType,
                         r.MonthlyRent,r.PreviousRent,r.PreviousCst,r.PreviousGst,r.PreviousParvanaFee,
                         r.PreviousSevakar,r.PreviousTotal,r.CurrentRent,r.CurrentCst,r.CurrentGst,
                         r.CurrentParvanaFee,r.CurrentSevakar,r.CurrentTotal,r.GalaArea,r.GalaAreaUnit,r.RawDataJson,
                         CASE WHEN r.RecordKind NOT IN ('Gale','Ota') THEN 'Not applicable'
                              WHEN NULLIF(r.PTNNumber,'') IS NULL THEN 'Missing PTN'
                              WHEN r.RecordKind='Ota' AND NULLIF(r.GalaOteNumber,'') IS NULL THEN 'Missing Ota number'
                              WHEN matches.MatchCount=0 THEN 'No exact match'
                              WHEN matches.MatchCount=1 THEN 'Matched'
                              ELSE 'Ambiguous match' END AS MandaiMatchStatus,
                         mandai.CustomerMasterId AS MatchedCustomerMasterId,
                         mandai.PTNNumber AS MatchedPTNNumber,
                         mandai.FirstNameMr AS MatchedFirstNameMr,
                         mandai.MiddleNameMr AS MatchedMiddleNameMr,
                         mandai.LastNameMr AS MatchedLastNameMr,
                         mandai.BusinessType AS MatchedBusinessType
                  FROM Market2Rows r
                  OUTER APPLY (
                      SELECT COUNT(*) AS MatchCount, MIN(c.CustomerMasterId) AS CustomerMasterId
                      FROM dbo.GaleOtaCustomerMaster c
                      WHERE (r.RecordKind='Gale' AND c.SourceType='Gale'
                             AND NULLIF(r.PTNNumber,'') IS NOT NULL AND c.PTNNumber=r.PTNNumber)
                         OR (r.RecordKind='Ota' AND c.SourceType='Ota'
                             AND NULLIF(r.PTNNumber,'') IS NOT NULL
                             AND NULLIF(r.GalaOteNumber,'') IS NOT NULL
                             AND c.PTNNumber=r.PTNNumber AND c.GaleOtaNumber=r.GalaOteNumber)
                  ) matches
                  LEFT JOIN dbo.GaleOtaCustomerMaster mandai
                    ON mandai.CustomerMasterId=matches.CustomerMasterId AND matches.MatchCount=1
                  WHERE r.ImportId=(SELECT TOP 1 ImportId FROM dbo.MasterImportHistory
                                    WHERE MasterType='Market2' AND Status='Committed'
                                    ORDER BY ImportId DESC)
                  ORDER BY r.SourceSheet,r.ExcelRowNumber");
            byte[] data = ExcelMasterService.WriteWorkbook("Market2",
                new[]
                {
                    "Import ID", "Source Sheet", "Excel Row", "Source Type", "Source ID", "Serial Number",
                    "Mandai Code", "Gala/Ota Number", "PTN Number", "First Name (Marathi)",
                    "Middle Name (Marathi)", "Last Name (Marathi)", "Business Type", "Monthly Rent",
                    "Previous Rent", "Previous CST", "Previous GST", "Previous Parvana Fee",
                    "Previous Sevakar", "Previous Total", "Current Rent", "Current CST", "Current GST",
                    "Current Parvana Fee", "Current Sevakar", "Current Total", "Gala Area",
                    "Gala Area Unit", "Raw Source Data (JSON)", "Mandai Match Status",
                    "Matched Customer Master ID", "Matched PTN", "Matched First Name (Marathi)",
                    "Matched Middle Name (Marathi)", "Matched Last Name (Marathi)",
                    "Matched Business Type"
                },
                new Market2DataProvider(table).GetRows());
            const string fileName = "Market-2-Backend-Data.xlsx";
            AuditLogger.Write(Context, "EXPORT", "Market2", null,
                "Market-2 backend data Excel export completed.", null,
                new Dictionary<string, object> { { "fileName", fileName }, { "recordCount", table.Rows.Count } },
                true, null);
            Download(data, fileName);
        }

        protected void btnSearchZone_Click(object sender, EventArgs e)
        {
            gvZones.PageIndex = 0;
            LoadZones();
        }

        protected void gvZones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvZones.PageIndex = e.NewPageIndex;
            LoadZones();
        }

        protected void btnSaveZone_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtZoneName.Text))
            {
                lblMessage.Text = "Enter a zone name.";
                return;
            }
            int zoneId = string.IsNullOrEmpty(hfZoneId.Value) ? 0 : Convert.ToInt32(hfZoneId.Value);
            bool isNew = zoneId == 0;
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = zoneId == 0 ? null : ReadAuditRow(connection, transaction,
                    "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                using (var command = new SqlCommand(
                    zoneId == 0
                        ? @"INSERT INTO dbo.ZoneMaster(ZoneCode,ZoneName,ZoneNameMr,IsActive)
                            VALUES(@Code,@Name,@Mr,1); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                        : @"UPDATE dbo.ZoneMaster SET ZoneCode=@Code,ZoneName=@Name,ZoneNameMr=@Mr,
                            UpdatedAt=SYSUTCDATETIME() WHERE ZoneId=@Id",
                    connection, transaction))
                {
                    command.Parameters.Add("@Code", SqlDbType.VarChar, 30).Value =
                        (object)DbText(txtZoneCode.Text) ?? DBNull.Value;
                    command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtZoneName.Text.Trim();
                    command.Parameters.Add("@Mr", SqlDbType.NVarChar, 150).Value =
                        (object)DbText(txtZoneMr.Text) ?? DBNull.Value;
                    if (zoneId == 0) zoneId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = zoneId;
                        command.ExecuteNonQuery();
                    }
                }
                var after = ReadAuditRow(connection, transaction,
                    "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                AuditLogger.Write(connection, transaction, Context, isNew ? "CREATE" : "UPDATE",
                    "Zone", zoneId.ToString(), "Zone master record saved.", before, after, true, null);
                transaction.Commit();
            }
            hfZoneId.Value = "";
            txtZoneCode.Text = "";
            txtZoneName.Text = "";
            txtZoneMr.Text = "";
            lblMessage.CssClass = "success";
            lblMessage.Text = "Zone saved.";
            LoadZones();
        }

        protected void gvZones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditZone" && e.CommandName != "ToggleZone") return;
            int zoneId = Convert.ToInt32(e.CommandArgument);
            if (e.CommandName == "EditZone")
            {
                var row = Database.Table(
                    "SELECT ZoneId,ZoneCode,ZoneName,ZoneNameMr FROM dbo.ZoneMaster WHERE ZoneId=@Id",
                    new SqlParameter("@Id", zoneId)).Rows[0];
                hfZoneId.Value = Convert.ToString(row["ZoneId"]);
                txtZoneCode.Text = Convert.ToString(row["ZoneCode"]);
                txtZoneName.Text = Convert.ToString(row["ZoneName"]);
                txtZoneMr.Text = Convert.ToString(row["ZoneNameMr"]);
            }
            if (e.CommandName == "ToggleZone")
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    var before = ReadAuditRow(connection, transaction,
                        "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                    using (var command = new SqlCommand(
                        @"UPDATE dbo.ZoneMaster SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,
                          UpdatedAt=SYSUTCDATETIME() WHERE ZoneId=@Id",
                        connection, transaction))
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = zoneId;
                        command.ExecuteNonQuery();
                    }
                    var after = ReadAuditRow(connection, transaction,
                        "SELECT ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster WHERE ZoneId=@Id", zoneId);
                    AuditLogger.Write(connection, transaction, Context, "STATUS_CHANGE", "Zone",
                        zoneId.ToString(), "Zone active status changed.", before, after, true, null);
                    transaction.Commit();
                }
                LoadZones();
            }
        }

        void LoadZones()
        {
            string sql = "SELECT ZoneId,ZoneCode,ZoneName,ZoneNameMr,IsActive FROM dbo.ZoneMaster";
            var parameters = new List<SqlParameter>();
            string search = txtZoneSearch.Text.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " WHERE ZoneCode LIKE @Search OR ZoneName LIKE @Search OR ZoneNameMr LIKE @Search";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY ZoneName";
            BindPagedGrid(gvZones, lblZonePageInfo, Database.Table(sql, parameters.ToArray()));
        }

        static void BindPagedGrid(GridView grid, Label summary, DataTable data)
        {
            int pageCount = Math.Max(1, (int)Math.Ceiling((double)data.Rows.Count / grid.PageSize));
            if (grid.PageIndex >= pageCount) grid.PageIndex = pageCount - 1;
            grid.DataSource = data;
            grid.DataBind();
            summary.Text = data.Rows.Count == 0
                ? "No records found."
                : "Page " + (grid.PageIndex + 1) + " of " + pageCount + " | " +
                  data.Rows.Count + " total records";
        }

        void ClearCustomerFields()
        {
            hfCustomerId.Value = "";
            txtCustomerGalaNo.Text = "";
            txtCustomerPtn.Text = "";
            txtCustomerFirst.Text = "";
            txtCustomerMiddle.Text = "";
            txtCustomerLast.Text = "";
            txtCustomerBusiness.Text = "";
        }

        Dictionary<string, object> ReadPethAudit(SqlConnection connection, SqlTransaction transaction,
            int? externalId, int pethId = 0)
        {
            string sql = pethId > 0
                ? "SELECT PethId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE PethId=@Id"
                : "SELECT PethId,ExternalPethId,PethName,PethNameMr,PethNameEn,IsActive FROM dbo.PethMaster WHERE ExternalPethId=@Id";
            return ReadAuditRow(connection, transaction, sql,
                pethId > 0 ? pethId : externalId.GetValueOrDefault());
        }

        Dictionary<string, object> ReadCustomerAudit(SqlConnection connection, SqlTransaction transaction, int customerId)
        {
            return ReadAuditRow(connection, transaction,
                @"SELECT CustomerMasterId,SourceType,PTNNumber,GaleOtaNumber,FirstNameMr,MiddleNameMr,
                         LastNameMr,BusinessType,IsActive
                  FROM dbo.GaleOtaCustomerMaster WHERE CustomerMasterId=@Id",
                customerId);
        }

        Dictionary<string, object> ReadAuditRow(SqlConnection connection, SqlTransaction transaction,
            string sql, int id)
        {
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    var values = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                        values[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    return values;
                }
            }
        }

        static bool SameDictionary(Dictionary<string, object> left, Dictionary<string, object> right)
        {
            if (left == null || right == null || left.Count != right.Count) return false;
            foreach (var pair in left)
            {
                object other;
                if (!right.TryGetValue(pair.Key, out other)) return false;
                if (!object.Equals(pair.Value, other)) return false;
            }
            return true;
        }

        static string DbText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        static bool HasXlsxExtension(string fileName)
        {
            return string.Equals(Path.GetExtension(fileName), ".xlsx", StringComparison.OrdinalIgnoreCase);
        }

        static string SafeImportFileName(string fileName, string fallback)
        {
            string safeName = Path.GetFileName(fileName ?? "");
            if (string.IsNullOrWhiteSpace(safeName)) safeName = fallback;
            return safeName.Length > 260 ? safeName.Substring(0, 260) : safeName;
        }

        void Download(byte[] data, string fileName)
        {
            Response.Clear();
            Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.BinaryWrite(data);
            Response.End();
        }

        sealed class PethDataProvider : ExcelMasterService.IDataRowProvider
        {
            readonly DataTable table;
            public PethDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetPethRows()
            {
                foreach (DataRow row in table.Rows)
                    yield return new object[] {
                        Convert.ToString(row["ExternalPethId"]),
                        Convert.ToString(row["PethNameMr"]),
                        Convert.ToString(row["PethNameEn"]),
                        Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                    };
            }
            public IEnumerable<IList<object>> GetCustomerRows(string sourceType)
            {
                yield break;
            }
        }

        sealed class CustomerDataProvider : ExcelMasterService.IDataRowProvider
        {
            readonly DataTable table;
            public CustomerDataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetPethRows()
            {
                yield break;
            }
            public IEnumerable<IList<object>> GetCustomerRows(string sourceType)
            {
                foreach (DataRow row in table.Rows)
                {
                    if (sourceType == "Ota")
                        yield return new object[] {
                            Convert.ToString(row["GaleOtaNumber"]),
                            Convert.ToString(row["PTNNumber"]),
                            Convert.ToString(row["FirstNameMr"]),
                            Convert.ToString(row["MiddleNameMr"]),
                            Convert.ToString(row["LastNameMr"]),
                            Convert.ToString(row["BusinessType"]),
                            sourceType,
                            Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                        };
                    else
                        yield return new object[] {
                            Convert.ToString(row["PTNNumber"]),
                            Convert.ToString(row["FirstNameMr"]),
                            Convert.ToString(row["MiddleNameMr"]),
                            Convert.ToString(row["LastNameMr"]),
                            Convert.ToString(row["BusinessType"]),
                            sourceType,
                            Convert.ToBoolean(row["IsActive"]) ? "Active" : "Inactive"
                        };
                }
            }
        }

        sealed class Market2DataProvider
        {
            readonly DataTable table;
            public Market2DataProvider(DataTable table) { this.table = table; }
            public IEnumerable<IList<object>> GetRows()
            {
                foreach (DataRow row in table.Rows)
                {
                        var values = new object[table.Columns.Count];
                        for (int i = 0; i < table.Columns.Count; i++)
                            values[i] = row.IsNull(i) ? "" : row[i];
                        yield return values;
                }
            }
        }
    }
}
