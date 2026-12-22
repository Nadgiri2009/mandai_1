using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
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

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Security.CurrentRole() != "SuperAdmin" && Security.CurrentRole() != "Admin")
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "MasterData", null,
                    "Unauthorized attempt to open master-data management.",
                    null, null, false, "Administrator role required.");
                Response.Redirect("~/Dashboard.aspx");
                return;
            }
            if (!IsPostBack)
            {
                string section = Request.QueryString["section"];
                if (section == "Gale" || section == "Ota" || section == "Zone")
                    ddlSection.SelectedValue = section;
                else ddlSection.SelectedValue = "Peth";
                ShowSection();
                LoadPeth();
                LoadCustomers();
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
            ShowSection();
            LoadCustomers();
        }

        void ShowSection()
        {
            string section = ddlSection.SelectedValue;
            pnlPeth.Visible = section == "Peth";
            pnlCustomers.Visible = section == "Gale" || section == "Ota";
            pnlZones.Visible = section == "Zone";
            pnlCustomerOtaNumber.Visible = section == "Ota";
            ltCustomerTitle.Text = section == "Ota"
                ? "Ota Customer Master"
                : "Gale Customer Master";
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
    }
}
