using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;

namespace MandaiSystem
{
    public partial class Masters : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string requestedSection = IsPostBack
                ? ddlSection.SelectedValue
                : Request.QueryString["section"];
            if (string.IsNullOrEmpty(requestedSection))
                requestedSection = "employees";
            if (!CanManageSection(requestedSection))
            {
                AuditLogger.Write(Context, "ACCESS_DENIED", "Masters", null,
                    "Unauthorized attempt to open master data management.",
                    null, null, false, "The matching master-data permission is required.");
                if (IsPostBack)
                {
                    Response.StatusCode = 403;
                    Response.Redirect("~/Dashboard.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                requestedSection = FirstAllowedSection();
                if (string.IsNullOrEmpty(requestedSection))
                {
                    Response.StatusCode = 403;
                    Response.Redirect("~/Dashboard.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }
            }
            if (!IsPostBack)
            {
                if (Security.HasPermission("Market.Manage"))
                    LoadMarkets();
                if (Security.CanManageRates())
                {
                    LoadTypes();
                    LoadGst();
                    LoadOtaGaleFee();
                }
                if (Security.CanManageUsers())
                    LoadEmployees();
                ddlSection.SelectedValue = requestedSection;
                ShowPanel();
                ShowOtaGaleFeeConfigurationMessage();
            }
        }

        static bool CanManageSection(string section)
        {
            switch ((section ?? "").Trim().ToLowerInvariant())
            {
                case "markets": return Security.HasPermission("Market.Manage");
                case "types":
                case "gst":
                case "ota-gale-fee": return Security.CanManageRates();
                case "employees": return Security.CanManageUsers();
                default: return false;
            }
        }

        static string FirstAllowedSection()
        {
            if (CanManageSection("employees")) return "employees";
            if (CanManageSection("markets")) return "markets";
            if (CanManageSection("gst")) return "gst";
            if (CanManageSection("types")) return "types";
            if (CanManageSection("ota-gale-fee")) return "ota-gale-fee";
            return "";
        }

        bool RequireSectionPermission(string section)
        {
            if (CanManageSection(section))
                return true;
            AuditLogger.Write(Context, "ACCESS_DENIED", "Masters", null,
                "Unauthorized attempt to modify master data.",
                null, null, false, "The matching master-data permission is required.");
            Response.StatusCode = 403;
            lblMessage.CssClass = "error";
            lblMessage.Text = "You are not authorized to manage this section.";
            return false;
        }

        void ShowPanel()
        {
            pnlMarkets.Visible = ddlSection.SelectedValue == "markets" && CanManageSection("markets");
            pnlTypes.Visible = ddlSection.SelectedValue == "types" && CanManageSection("types");
            pnlGst.Visible = ddlSection.SelectedValue == "gst" && CanManageSection("gst");
            pnlOtaGaleFee.Visible = ddlSection.SelectedValue == "ota-gale-fee" && CanManageSection("ota-gale-fee");
            pnlEmployees.Visible = ddlSection.SelectedValue == "employees" && CanManageSection("employees");
        }

        protected void ddlSection_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!CanManageSection(ddlSection.SelectedValue))
            {
                RequireSectionPermission(ddlSection.SelectedValue);
                return;
            }
            if (ddlSection.SelectedValue == "ota-gale-fee")
                LoadOtaGaleFee();
            ShowPanel();
            ShowOtaGaleFeeConfigurationMessage();
        }

        void ShowOtaGaleFeeConfigurationMessage()
        {
            if (pnlOtaGaleFee.Visible && string.IsNullOrWhiteSpace(txtOtaGaleFee.Text))
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "The OTA/Gale Parvana fee is not configured. Enter the approved fee before creating OTA/Gale receipts.";
            }
            else if (!pnlOtaGaleFee.Visible && lblMessage.Text.IndexOf("OTA/Gale Parvana fee is not configured.", StringComparison.Ordinal) == 0)
                lblMessage.Text = "";
        }

        void LoadOtaGaleFee()
        {
            object fee = Database.Scalar(
                "SELECT ParvanaFeeAmount FROM dbo.OtaGaleParvanaConfiguration WHERE ConfigurationId=1");
            if (fee == null || fee == DBNull.Value)
                txtOtaGaleFee.Text = "";
            else
                txtOtaGaleFee.Text = Convert.ToDecimal(fee).ToString("0.00", CultureInfo.InvariantCulture);
            LoadOtaGaleFeeHistory();
        }

        void LoadOtaGaleFeeHistory()
        {
            gvOtaGaleFeeHistory.DataSource = Database.Table(
                @"SELECT ROW_NUMBER() OVER (ORDER BY h.ChangedAt DESC,h.HistoryId DESC) AS SerialNumber,
                         h.PreviousFeeAmount,h.NewFeeAmount,h.ChangedAt,
                         COALESCE(u.FullName,u.MobileNumber,'Unknown') AS ChangedByName
                  FROM dbo.OtaGaleParvanaFeeHistory h
                  LEFT JOIN Users u ON u.UserId=h.ChangedBy
                  ORDER BY h.ChangedAt DESC,h.HistoryId DESC");
            gvOtaGaleFeeHistory.DataBind();
        }

        protected void gvOtaGaleFeeHistory_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            if (!RequireSectionPermission("ota-gale-fee"))
                return;
            gvOtaGaleFeeHistory.PageIndex = e.NewPageIndex;
            LoadOtaGaleFeeHistory();
        }

        protected void btnSaveOtaGaleFee_Click(object sender, EventArgs e)
        {
            if (!RequireSectionPermission("ota-gale-fee"))
                return;
            decimal fee;
            if (!decimal.TryParse(txtOtaGaleFee.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out fee) ||
                fee < 0m || fee > 1000000m)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Enter a fee between 0 and 1,000,000.";
                return;
            }

            try
            {
                bool changed;
                bool created;
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    decimal previousFee;
                    using (var read = new SqlCommand(
                        "SELECT ParvanaFeeAmount FROM dbo.OtaGaleParvanaConfiguration WITH (UPDLOCK,HOLDLOCK) WHERE ConfigurationId=1",
                        connection, transaction))
                    {
                        object current = read.ExecuteScalar();
                        created = current == null || current == DBNull.Value;
                        previousFee = created ? 0m : Convert.ToDecimal(current);
                    }

                    changed = created || previousFee != fee;
                    if (created)
                    {
                        using (var insert = new SqlCommand(
                            @"INSERT INTO dbo.OtaGaleParvanaConfiguration(ConfigurationId,ParvanaFeeAmount,UpdatedBy)
                              VALUES(1,@Fee,@UserId)",
                            connection, transaction))
                        {
                            insert.Parameters.Add("@Fee", SqlDbType.Decimal).Precision = 10;
                            insert.Parameters["@Fee"].Scale = 2;
                            insert.Parameters["@Fee"].Value = fee;
                            insert.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                            insert.ExecuteNonQuery();
                        }
                        AuditLogger.Write(connection, transaction, Context, "CREATE",
                            "OtaGaleParvanaConfiguration", "1", "OTA/Gale Parvana fee configured.",
                            null,
                            new System.Collections.Generic.Dictionary<string, object>
                            {
                                { "feeAmount", fee }
                            }, true, null);
                    }
                    else if (changed)
                    {
                        using (var update = new SqlCommand(
                            @"UPDATE dbo.OtaGaleParvanaConfiguration
                              SET ParvanaFeeAmount=@Fee,UpdatedAt=SYSUTCDATETIME(),UpdatedBy=@UserId
                              WHERE ConfigurationId=1",
                            connection, transaction))
                        {
                            update.Parameters.Add("@Fee", SqlDbType.Decimal).Precision = 10;
                            update.Parameters["@Fee"].Scale = 2;
                            update.Parameters["@Fee"].Value = fee;
                            update.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                            if (update.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The OTA/Gale Parvana fee configuration could not be updated.");
                        }

                        using (var history = new SqlCommand(
                            @"INSERT INTO dbo.OtaGaleParvanaFeeHistory(PreviousFeeAmount,NewFeeAmount,ChangedBy)
                              VALUES(@PreviousFee,@NewFee,@UserId)",
                            connection, transaction))
                        {
                            history.Parameters.Add("@PreviousFee", SqlDbType.Decimal).Precision = 10;
                            history.Parameters["@PreviousFee"].Scale = 2;
                            history.Parameters["@PreviousFee"].Value = previousFee;
                            history.Parameters.Add("@NewFee", SqlDbType.Decimal).Precision = 10;
                            history.Parameters["@NewFee"].Scale = 2;
                            history.Parameters["@NewFee"].Value = fee;
                            history.Parameters.Add("@UserId", SqlDbType.Int).Value = Security.CurrentUserId();
                            history.ExecuteNonQuery();
                        }

                        AuditLogger.Write(connection, transaction, Context, "UPDATE",
                            "OtaGaleParvanaConfiguration", "1", "OTA/Gale Parvana fee changed.",
                            new System.Collections.Generic.Dictionary<string, object>
                            {
                                { "feeAmount", previousFee }
                            },
                            new System.Collections.Generic.Dictionary<string, object>
                            {
                                { "feeAmount", fee }
                            }, true, null);
                    }
                    transaction.Commit();
                }

                lblMessage.CssClass = "success";
                lblMessage.Text = created
                    ? "OTA/Gale Parvana fee configured."
                    : changed
                    ? "OTA/Gale Parvana fee saved and change recorded."
                    : "The fee is unchanged; no history entry was added.";
                LoadOtaGaleFee();
            }
            catch (Exception ex)
            {
                AuditLogger.Write(Context, "UPDATE_FAILED", "OtaGaleParvanaConfiguration", "1",
                    "OTA/Gale Parvana fee update failed.", null, null, false,
                    "Fee update transaction did not complete.");
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not save the OTA/Gale Parvana fee: " + ex.Message;
            }
        }

        void LoadMarkets()
        {
            string sql = "SELECT MarketId,MarketCode,MarketName,MarketNameMr,Ward,IsActive FROM Markets";
            var parameters = new System.Collections.Generic.List<SqlParameter>();
            string search = txtMarketSearch.Text.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " WHERE MarketCode LIKE @Search OR MarketName LIKE @Search OR MarketNameMr LIKE @Search OR Ward LIKE @Search";
                parameters.Add(new SqlParameter("@Search", "%" + search + "%"));
            }
            sql += " ORDER BY MarketName";
            BindPagedGrid(gvMarkets, lblMarketsPageInfo, Database.Table(sql, parameters.ToArray()));
        }

        protected void btnSearchMarkets_Click(object sender, EventArgs e)
        {
            gvMarkets.PageIndex = 0;
            LoadMarkets();
        }

        protected void gvMarkets_PageIndexChanging(object sender, System.Web.UI.WebControls.GridViewPageEventArgs e)
        {
            gvMarkets.PageIndex = e.NewPageIndex;
            LoadMarkets();
        }
        protected void btnSaveMarket_Click(object sender, EventArgs e)
        {
            if (!RequireSectionPermission("markets"))
                return;
            if (string.IsNullOrWhiteSpace(txtMarketCode.Text) || string.IsNullOrWhiteSpace(txtMarketName.Text))
            { lblMessage.Text="Market code and name are required."; return; }
            bool isCreate = string.IsNullOrEmpty(hfMarketId.Value);
            int marketId = isCreate ? 0 : Convert.ToInt32(hfMarketId.Value);
            using (var connection = Database.OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                var before = isCreate ? null : ReadAuditValues(connection, transaction,
                    @"SELECT MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive
                      FROM Markets WHERE MarketId=@Id", marketId);
                var values = new System.Collections.Generic.Dictionary<string, object>
                {
                    { "MarketCode", txtMarketCode.Text.Trim().ToUpperInvariant() },
                    { "MarketName", txtMarketName.Text.Trim() },
                    { "MarketNameMr", AuditValue(txtMarketNameMr.Text) },
                    { "Address", AuditValue(txtAddress.Text) },
                    { "Ward", AuditValue(txtWard.Text) },
                    { "IsActive", true }
                };
                using (var command = new SqlCommand(isCreate
                    ? @"INSERT INTO Markets(MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive)
                        VALUES(@Code,@Name,@NameMr,@Address,@Ward,1); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                    : @"UPDATE Markets SET MarketCode=@Code,MarketName=@Name,MarketNameMr=@NameMr,
                        Address=@Address,Ward=@Ward WHERE MarketId=@Id",
                    connection, transaction))
                {
                    command.Parameters.Add("@Code", SqlDbType.VarChar, 10).Value = values["MarketCode"];
                    command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = values["MarketName"];
                    command.Parameters.Add("@NameMr", SqlDbType.NVarChar, 150).Value = DbValue(values["MarketNameMr"]);
                    command.Parameters.Add("@Address", SqlDbType.NVarChar, 300).Value = DbValue(values["Address"]);
                    command.Parameters.Add("@Ward", SqlDbType.NVarChar, 50).Value = DbValue(values["Ward"]);
                    if (isCreate)
                        marketId = Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id", SqlDbType.Int).Value = marketId;
                        if (command.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("The market could not be updated.");
                    }
                }
                var after = isCreate ? values : ReadAuditValues(connection, transaction,
                    @"SELECT MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive
                      FROM Markets WHERE MarketId=@Id", marketId);
                AuditLogger.Write(connection, transaction, Context, isCreate ? "CREATE" : "UPDATE",
                    "Market", marketId.ToString(), isCreate ? "Market created." : "Market details updated.",
                    before, after, true, null);
                transaction.Commit();
            }
            hfMarketId.Value=""; txtMarketCode.Text=""; txtMarketName.Text=""; txtMarketNameMr.Text=""; txtAddress.Text=""; txtWard.Text="";
            lblMessage.CssClass="success"; lblMessage.Text="Market saved.";
            LoadMarkets();
        }
        protected void gvMarkets_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (!RequireSectionPermission("markets"))
                return;
            if(e.CommandName!="EditMarket" && e.CommandName!="ToggleMarket" && e.CommandName!="DeleteMarket") return;
            int id=Convert.ToInt32(e.CommandArgument);
            if(e.CommandName=="EditMarket")
            {
                var r=Database.Table("SELECT * FROM Markets WHERE MarketId=@Id",new SqlParameter("@Id",id)).Rows[0];
                hfMarketId.Value=id.ToString(); txtMarketCode.Text=Convert.ToString(r["MarketCode"]); txtMarketName.Text=Convert.ToString(r["MarketName"]);
                txtMarketNameMr.Text=Convert.ToString(r["MarketNameMr"]); txtAddress.Text=Convert.ToString(r["Address"]); txtWard.Text=Convert.ToString(r["Ward"]);
            }
            if(e.CommandName=="ToggleMarket")
            {
                using(var connection=Database.OpenConnection())
                using(var transaction=connection.BeginTransaction())
                {
                    var before=ReadAuditValues(connection,transaction,
                        "SELECT MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive FROM Markets WHERE MarketId=@Id",id);
                    using(var update=new SqlCommand(
                        "UPDATE Markets SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END WHERE MarketId=@Id",
                        connection,transaction))
                    {
                        update.Parameters.Add("@Id",SqlDbType.Int).Value=id;
                        if(update.ExecuteNonQuery()!=1)throw new InvalidOperationException("The market status could not be changed.");
                    }
                    var after=ReadAuditValues(connection,transaction,
                        "SELECT MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive FROM Markets WHERE MarketId=@Id",id);
                    AuditLogger.Write(connection,transaction,Context,"STATUS_CHANGE","Market",id.ToString(),
                        "Market active status changed.",before,after,true,null);
                    transaction.Commit();
                }
                LoadMarkets();
            }
            if(e.CommandName=="DeleteMarket")
            {
                if (Security.CurrentRole() != "SuperAdmin")
                {
                    lblMessage.CssClass="error";
                    lblMessage.Text="Only a SuperAdmin can delete a market.";
                    return;
                }
                try
                {
                    using (var connection = Database.OpenConnection())
                    using (var transaction = connection.BeginTransaction())
                    {
                        var before = ReadAuditValues(connection, transaction,
                            @"SELECT MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive
                              FROM Markets WHERE MarketId=@Id", id);
                        using (var delete = new SqlCommand("DELETE FROM Markets WHERE MarketId=@Id", connection, transaction))
                        {
                            delete.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            if (delete.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("The market could not be deleted.");
                        }
                        AuditLogger.Write(connection, transaction, Context, "DELETE", "Market", id.ToString(),
                            "Market deleted.", before, null, true, null);
                        transaction.Commit();
                    }
                    LoadMarkets();
                }
                catch(Exception ex)
                {
                    AuditLogger.Write(Context, "DELETE_FAILED", "Market", id.ToString(),
                        "Market deletion failed.", null, null, false,
                        "The market could not be deleted.");
                    lblMessage.Text="Could not delete market: "+ex.Message;
                }
            }
        }

        void LoadTypes()
        {
            string sql="SELECT ReceiptTypeId,TypeName,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount,IsActive FROM ReceiptTypes";
            var parameters=new System.Collections.Generic.List<SqlParameter>();
            string search=txtTypeSearch.Text.Trim();
            if(!string.IsNullOrWhiteSpace(search))
            {
                sql+=" WHERE TypeName LIKE @Search";
                parameters.Add(new SqlParameter("@Search","%"+search+"%"));
            }
            sql+=" ORDER BY TypeName";
            BindPagedGrid(gvTypes,lblTypesPageInfo,Database.Table(sql,parameters.ToArray()));
        }
        protected void btnSearchTypes_Click(object sender,EventArgs e){gvTypes.PageIndex=0;LoadTypes();}
        protected void gvTypes_PageIndexChanging(object sender,System.Web.UI.WebControls.GridViewPageEventArgs e)
        {gvTypes.PageIndex=e.NewPageIndex;LoadTypes();}
        protected void btnSaveType_Click(object sender,EventArgs e)
        {
            if (!RequireSectionPermission("types"))
                return;
            decimal baseAmount,cgst,sgst;
            decimal? fixedBase=decimal.TryParse(txtFixedBase.Text,out baseAmount)?(decimal?)baseAmount:null;
            decimal? fixedCgst=decimal.TryParse(txtFixedCgst.Text,out cgst)?(decimal?)cgst:null;
            decimal? fixedSgst=decimal.TryParse(txtFixedSgst.Text,out sgst)?(decimal?)sgst:null;
            bool isCreate=string.IsNullOrEmpty(hfTypeId.Value);
            int typeId=isCreate?0:Convert.ToInt32(hfTypeId.Value);
            using(var connection=Database.OpenConnection())
            using(var transaction=connection.BeginTransaction())
            {
                var before=isCreate?null:ReadAuditValues(connection,transaction,
                    "SELECT TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id",typeId);
                var values=new System.Collections.Generic.Dictionary<string,object>
                {
                    {"TypeName",txtTypeName.Text.Trim()},{"IsActive",true},
                    {"FixedBaseAmount",fixedBase},{"FixedCGSTAmount",fixedCgst},{"FixedSGSTAmount",fixedSgst}
                };
                using(var command=new SqlCommand(isCreate
                    ? "INSERT INTO ReceiptTypes(TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount) VALUES(@Name,1,@Base,@CGST,@SGST); SELECT CAST(SCOPE_IDENTITY() AS INT);"
                    : "UPDATE ReceiptTypes SET TypeName=@Name,FixedBaseAmount=@Base,FixedCGSTAmount=@CGST,FixedSGSTAmount=@SGST WHERE ReceiptTypeId=@Id",connection,transaction))
                {
                    command.Parameters.Add("@Name",SqlDbType.NVarChar,50).Value=values["TypeName"];
                    command.Parameters.Add("@Base",SqlDbType.Decimal).Value=(object)fixedBase??DBNull.Value;
                    command.Parameters.Add("@CGST",SqlDbType.Decimal).Value=(object)fixedCgst??DBNull.Value;
                    command.Parameters.Add("@SGST",SqlDbType.Decimal).Value=(object)fixedSgst??DBNull.Value;
                    if(isCreate)typeId=Convert.ToInt32(command.ExecuteScalar());
                    else
                    {
                        command.Parameters.Add("@Id",SqlDbType.Int).Value=typeId;
                        if(command.ExecuteNonQuery()!=1)throw new InvalidOperationException("The receipt type could not be updated.");
                    }
                }
                var after=isCreate?values:ReadAuditValues(connection,transaction,
                    "SELECT TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id",typeId);
                AuditLogger.Write(connection,transaction,Context,isCreate?"CREATE":"UPDATE","ReceiptType",typeId.ToString(),
                    isCreate?"Receipt type created.":"Receipt type updated.",before,after,true,null);
                transaction.Commit();
            }
            hfTypeId.Value=""; txtTypeName.Text=""; txtFixedBase.Text=""; txtFixedCgst.Text=""; txtFixedSgst.Text="";
            lblMessage.CssClass="success";lblMessage.Text="Receipt type saved.";LoadTypes();
        }
        protected void gvTypes_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (!RequireSectionPermission("types"))
                return;
            if(e.CommandName!="EditType" && e.CommandName!="ToggleType") return;
            int id=Convert.ToInt32(e.CommandArgument);
            if(e.CommandName=="EditType")
            {
                var r=Database.Table("SELECT * FROM ReceiptTypes WHERE ReceiptTypeId=@Id",new SqlParameter("@Id",id)).Rows[0];
                hfTypeId.Value=id.ToString();txtTypeName.Text=Convert.ToString(r["TypeName"]);txtFixedBase.Text=r["FixedBaseAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedBaseAmount"]).ToString("0.00");txtFixedCgst.Text=r["FixedCGSTAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedCGSTAmount"]).ToString("0.00");txtFixedSgst.Text=r["FixedSGSTAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedSGSTAmount"]).ToString("0.00");
            }
            if(e.CommandName=="ToggleType")
            {
                using(var connection=Database.OpenConnection())
                using(var transaction=connection.BeginTransaction())
                {
                    var before=ReadAuditValues(connection,transaction,
                        "SELECT TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id",id);
                    using(var update=new SqlCommand(
                        "UPDATE ReceiptTypes SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END WHERE ReceiptTypeId=@Id",
                        connection,transaction))
                    {
                        update.Parameters.Add("@Id",SqlDbType.Int).Value=id;
                        if(update.ExecuteNonQuery()!=1)throw new InvalidOperationException("The receipt type status could not be changed.");
                    }
                    var after=ReadAuditValues(connection,transaction,
                        "SELECT TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount FROM ReceiptTypes WHERE ReceiptTypeId=@Id",id);
                    AuditLogger.Write(connection,transaction,Context,"STATUS_CHANGE","ReceiptType",id.ToString(),
                        "Receipt type active status changed.",before,after,true,null);
                    transaction.Commit();
                }
                LoadTypes();
            }
        }

        void LoadGst()
        {
            ddlGstMarket.Items.Clear();ddlGstMarket.Items.Add(new System.Web.UI.WebControls.ListItem("Global",""));
            foreach(DataRow r in Database.Table("SELECT MarketId,MarketName FROM Markets WHERE IsActive=1 ORDER BY MarketName").Rows)
                ddlGstMarket.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(r["MarketName"]),Convert.ToString(r["MarketId"])));
            string sql=@"SELECT COALESCE(m.MarketName,'Global') AS MarketName,g.CGSTPercent,g.SGSTPercent,g.ParvanaFeeAmount,g.EffectiveFrom
                         FROM GSTConfiguration g LEFT JOIN Markets m ON m.MarketId=g.MarketId";
            var parameters=new System.Collections.Generic.List<SqlParameter>();
            string search=txtGstSearch.Text.Trim();
            if(!string.IsNullOrWhiteSpace(search))
            {
                sql+=" WHERE COALESCE(m.MarketName,'Global') LIKE @Search";
                parameters.Add(new SqlParameter("@Search","%"+search+"%"));
            }
            sql+=" ORDER BY g.EffectiveFrom DESC";
            BindPagedGrid(gvGst,lblGstPageInfo,Database.Table(sql,parameters.ToArray()));
        }
        protected void btnSearchGst_Click(object sender,EventArgs e){gvGst.PageIndex=0;LoadGst();}
        protected void gvGst_PageIndexChanging(object sender,System.Web.UI.WebControls.GridViewPageEventArgs e)
        {gvGst.PageIndex=e.NewPageIndex;LoadGst();}
        protected void btnSaveGst_Click(object sender,EventArgs e)
        {
            if (!RequireSectionPermission("gst"))
                return;
            decimal cgst,sgst,fee;DateTime effective;
            if(!decimal.TryParse(txtCgst.Text,out cgst)||!decimal.TryParse(txtSgst.Text,out sgst)||!decimal.TryParse(txtParvana.Text,out fee)||!DateTime.TryParse(txtEffective.Text,out effective))
            {lblMessage.Text="Enter valid GST values and effective date.";return;}
            object marketId=string.IsNullOrEmpty(ddlGstMarket.SelectedValue)?(object)DBNull.Value:ddlGstMarket.SelectedValue;
            using(var connection=Database.OpenConnection())
            using(var transaction=connection.BeginTransaction())
            {
                int configId;
                using(var insert=new SqlCommand(
                    @"INSERT INTO GSTConfiguration(MarketId,CGSTPercent,SGSTPercent,ParvanaFeeAmount,EffectiveFrom)
                      VALUES(@MarketId,@CGST,@SGST,@Parvana,@Effective); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    connection,transaction))
                {
                    insert.Parameters.Add("@MarketId",SqlDbType.Int).Value=marketId;
                    insert.Parameters.Add("@CGST",SqlDbType.Decimal).Value=cgst;
                    insert.Parameters.Add("@SGST",SqlDbType.Decimal).Value=sgst;
                    insert.Parameters.Add("@Parvana",SqlDbType.Decimal).Value=fee;
                    insert.Parameters.Add("@Effective",SqlDbType.Date).Value=effective.Date;
                    configId=Convert.ToInt32(insert.ExecuteScalar());
                }
                var values=new System.Collections.Generic.Dictionary<string,object>
                {
                    {"marketId",marketId==DBNull.Value?null:marketId},
                    {"cgstPercent",cgst},{"sgstPercent",sgst},{"parvanaFeeAmount",fee},{"effectiveFrom",effective.Date}
                };
                AuditLogger.Write(connection,transaction,Context,"CREATE","GSTConfiguration",configId.ToString(),
                    "GST configuration created.",null,values,true,null);
                transaction.Commit();
            }
            lblMessage.CssClass="success";lblMessage.Text="GST configuration saved.";LoadGst();
        }

        void LoadEmployees()
        {
            string sql=@"SELECT u.UserId,u.FullName,u.MobileNumber,u.IsActive,r.RoleName
                         FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId";
            var parameters=new System.Collections.Generic.List<SqlParameter>();
            string search=txtEmployeeSearch.Text.Trim();
            if(!string.IsNullOrWhiteSpace(search))
            {
                sql+=" WHERE u.FullName LIKE @Search OR u.MobileNumber LIKE @Search OR r.RoleName LIKE @Search";
                parameters.Add(new SqlParameter("@Search","%"+search+"%"));
            }
            sql+=" ORDER BY u.FullName";
            BindPagedGrid(gvEmployees,lblEmployeesPageInfo,Database.Table(sql,parameters.ToArray()));
            string rolesSql = "SELECT RoleId,RoleName FROM Roles WHERE IsActive=1";
            if (!IsCurrentSuperAdmin())
                rolesSql += " AND RoleName<>'SuperAdmin'";
            ddlEmployeeRole.DataSource=Database.Table(rolesSql + " ORDER BY RoleName");
            ddlEmployeeRole.DataTextField="RoleName";ddlEmployeeRole.DataValueField="RoleId";ddlEmployeeRole.DataBind();
            var assignmentEmployee = FindEmployeeControl("ddlAssignmentEmployee") as System.Web.UI.WebControls.DropDownList;
            assignmentEmployee.DataSource = Database.Table(
                @"SELECT u.UserId, u.FullName + N' (' + r.RoleName + N')' AS DisplayName
                  FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                  WHERE u.IsActive=1 AND r.IsActive=1 AND r.RoleName IN ('Employee','Market Officer')
                  ORDER BY u.FullName");
            assignmentEmployee.DataTextField = "DisplayName";
            assignmentEmployee.DataValueField = "UserId";
            assignmentEmployee.DataBind();
            assignmentEmployee.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select user...", ""));

            var assignmentMarket = FindEmployeeControl("ddlAssignmentMarket") as System.Web.UI.WebControls.DropDownList;
            assignmentMarket.DataSource = Database.Table(
                "SELECT MarketId,MarketName FROM dbo.Markets WHERE IsActive=1 ORDER BY MarketName");
            assignmentMarket.DataTextField = "MarketName";
            assignmentMarket.DataValueField = "MarketId";
            assignmentMarket.DataBind();
            assignmentMarket.Items.Insert(0, new System.Web.UI.WebControls.ListItem("Select market...", ""));
            var assignedFrom = FindEmployeeControl("txtAssignmentFrom") as System.Web.UI.WebControls.TextBox;
            if (string.IsNullOrEmpty(assignedFrom.Text))
                assignedFrom.Text = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            LoadEmployeeAssignments();
        }
        protected void btnSearchEmployees_Click(object sender,EventArgs e){gvEmployees.PageIndex=0;LoadEmployees();}
        protected void gvEmployees_PageIndexChanging(object sender,System.Web.UI.WebControls.GridViewPageEventArgs e)
        {gvEmployees.PageIndex=e.NewPageIndex;LoadEmployees();}

        protected void ddlAssignmentEmployee_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!RequireSectionPermission("employees"))
                return;
            LoadEmployeeAssignments();
        }

        void LoadEmployeeAssignments()
        {
            var employee = FindEmployeeControl("ddlAssignmentEmployee") as System.Web.UI.WebControls.DropDownList;
            var grid = FindEmployeeControl("gvAssignments") as System.Web.UI.WebControls.GridView;
            int userId;
            if (employee == null || grid == null || !int.TryParse(employee.SelectedValue, out userId))
            {
                if (grid != null)
                {
                    grid.DataSource = null;
                    grid.DataBind();
                }
                return;
            }
            grid.DataSource = Database.Table(
                @"SELECT a.Id,m.MarketName,a.AssignedFrom,a.AssignedTo,a.IsActive
                  FROM dbo.EmployeeMarketAssignment a
                  INNER JOIN dbo.Markets m ON m.MarketId=a.MarketId
                  WHERE a.UserId=@UserId
                  ORDER BY a.IsActive DESC,a.AssignedFrom DESC,a.Id DESC",
                new SqlParameter("@UserId", userId));
            grid.DataBind();
        }

        protected void btnAssignMarket_Click(object sender, EventArgs e)
        {
            if (!RequireSectionPermission("employees"))
                return;
            var employee = FindEmployeeControl("ddlAssignmentEmployee") as System.Web.UI.WebControls.DropDownList;
            var market = FindEmployeeControl("ddlAssignmentMarket") as System.Web.UI.WebControls.DropDownList;
            var fromInput = FindEmployeeControl("txtAssignmentFrom") as System.Web.UI.WebControls.TextBox;
            var toInput = FindEmployeeControl("txtAssignmentTo") as System.Web.UI.WebControls.TextBox;
            int userId, marketId;
            DateTime assignedFrom, assignedTo = DateTime.MinValue;
            if (employee == null || market == null || fromInput == null || toInput == null ||
                !int.TryParse(employee.SelectedValue, out userId) ||
                !int.TryParse(market.SelectedValue, out marketId) ||
                !DateTime.TryParseExact(fromInput.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out assignedFrom) ||
                (!string.IsNullOrWhiteSpace(toInput.Text) &&
                 !DateTime.TryParseExact(toInput.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out assignedTo)))
            {
                lblMessage.CssClass="error";
                lblMessage.Text="Select an employee, market, and valid assignment dates.";
                return;
            }
            bool hasAssignedTo = !string.IsNullOrWhiteSpace(toInput.Text);
            if (hasAssignedTo && assignedTo.Date < assignedFrom.Date)
            {
                lblMessage.CssClass="error";
                lblMessage.Text="The assignment end date cannot be before its start date.";
                return;
            }
            if (Convert.ToInt32(Database.Scalar(
                @"SELECT COUNT(*)
                  FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                  WHERE u.UserId=@UserId AND u.IsActive=1 AND r.IsActive=1
                    AND r.RoleName IN ('Employee','Market Officer')",
                new SqlParameter("@UserId", userId))) != 1 ||
                Convert.ToInt32(Database.Scalar(
                    "SELECT COUNT(*) FROM dbo.Markets WHERE MarketId=@MarketId AND IsActive=1",
                    new SqlParameter("@MarketId", marketId))) != 1)
            {
                lblMessage.CssClass="error";
                lblMessage.Text="Only an active Employee or Market Officer can be assigned to an active market.";
                return;
            }

            bool reloadAssignments = false;
            using (var connection=Database.OpenConnection())
            using (var transaction=connection.BeginTransaction())
            {
                bool committed = false;
                try
                {
                    using (var overlap = new SqlCommand(
                        @"SELECT COUNT(*)
                          FROM dbo.EmployeeMarketAssignment WITH (UPDLOCK,HOLDLOCK)
                          WHERE UserId=@UserId AND MarketId=@MarketId AND IsActive=1
                            AND (@AssignedTo IS NULL OR AssignedFrom<=@AssignedTo)
                            AND (AssignedTo IS NULL OR AssignedTo>=@AssignedFrom)",
                        connection, transaction))
                    {
                        overlap.Parameters.Add("@UserId",SqlDbType.Int).Value=userId;
                        overlap.Parameters.Add("@MarketId",SqlDbType.Int).Value=marketId;
                        overlap.Parameters.Add("@AssignedFrom",SqlDbType.Date).Value=assignedFrom.Date;
                        overlap.Parameters.Add("@AssignedTo",SqlDbType.Date).Value=
                            hasAssignedTo ? (object)assignedTo.Date : DBNull.Value;
                        if (Convert.ToInt32(overlap.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("An active assignment already overlaps these dates.");
                    }

                    int assignmentId;
                    using (var insert=new SqlCommand(
                        @"INSERT INTO dbo.EmployeeMarketAssignment
                            (UserId,MarketId,AssignedFrom,AssignedTo,IsActive,IsPrimary)
                          VALUES(@UserId,@MarketId,@AssignedFrom,@AssignedTo,1,0);
                          SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        connection,transaction))
                    {
                        insert.Parameters.Add("@UserId",SqlDbType.Int).Value=userId;
                        insert.Parameters.Add("@MarketId",SqlDbType.Int).Value=marketId;
                        insert.Parameters.Add("@AssignedFrom",SqlDbType.Date).Value=assignedFrom.Date;
                        insert.Parameters.Add("@AssignedTo",SqlDbType.Date).Value=
                            hasAssignedTo ? (object)assignedTo.Date : DBNull.Value;
                        assignmentId=Convert.ToInt32(insert.ExecuteScalar());
                    }
                    var values = new System.Collections.Generic.Dictionary<string,object>
                    {
                        {"UserId",userId},{"MarketId",marketId},
                        {"AssignedFrom",assignedFrom.Date},
                        {"AssignedTo",hasAssignedTo ? (object)assignedTo.Date : null},
                        {"IsActive",true}
                    };
                    AuditLogger.Write(connection,transaction,Context,"CREATE","EmployeeMarketAssignment",
                        assignmentId.ToString(CultureInfo.InvariantCulture),
                        "Employee or Market Officer assigned to a market.",null,values,true,null);
                    transaction.Commit();
                    committed = true;
                    reloadAssignments = true;
                    lblMessage.CssClass="success";
                    lblMessage.Text="Market assignment saved.";
                }
                catch (Exception ex)
                {
                    if (!committed)
                        transaction.Rollback();
                    AuditLogger.Write(Context,"CREATE_FAILED","EmployeeMarketAssignment",null,
                        "Market assignment could not be created.",null,null,false,
                        "Assignment transaction did not complete.");
                    lblMessage.CssClass="error";
                    lblMessage.Text="Could not assign the market: "+ex.Message;
                }
            }
            if (reloadAssignments)
                LoadEmployeeAssignments();
        }

        protected void gvAssignments_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (!RequireSectionPermission("employees") || e.CommandName!="RevokeAssignment")
                return;
            int assignmentId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument),out assignmentId))
                return;
            bool reloadAssignments = false;
            using (var connection=Database.OpenConnection())
            using (var transaction=connection.BeginTransaction())
            {
                bool committed = false;
                try
                {
                    var before=ReadAuditValues(connection,transaction,
                        @"SELECT UserId,MarketId,AssignedFrom,AssignedTo,IsActive
                          FROM dbo.EmployeeMarketAssignment WHERE Id=@Id",assignmentId);
                    using (var update=new SqlCommand(
                        @"UPDATE dbo.EmployeeMarketAssignment
                          SET IsActive=0,UpdatedAt=SYSUTCDATETIME()
                          WHERE Id=@Id AND IsActive=1",
                        connection,transaction))
                    {
                        update.Parameters.Add("@Id",SqlDbType.Int).Value=assignmentId;
                        if(update.ExecuteNonQuery()!=1)
                            throw new InvalidOperationException("The assignment is no longer active.");
                    }
                    var after=ReadAuditValues(connection,transaction,
                        @"SELECT UserId,MarketId,AssignedFrom,AssignedTo,IsActive
                          FROM dbo.EmployeeMarketAssignment WHERE Id=@Id",assignmentId);
                    AuditLogger.Write(connection,transaction,Context,"REVOKE","EmployeeMarketAssignment",
                        assignmentId.ToString(CultureInfo.InvariantCulture),
                        "Market assignment revoked.",before,after,true,null);
                    transaction.Commit();
                    committed = true;
                    reloadAssignments = true;
                    lblMessage.CssClass="success";
                    lblMessage.Text="Market assignment revoked. The user's scope is updated on their next request.";
                }
                catch (Exception ex)
                {
                    if (!committed)
                        transaction.Rollback();
                    lblMessage.CssClass="error";
                    lblMessage.Text="Could not revoke the market assignment: "+ex.Message;
                }
            }
            if (reloadAssignments)
                LoadEmployeeAssignments();
        }

        Control FindEmployeeControl(string id)
        {
            return pnlEmployees.FindControl(id);
        }
        protected void btnSaveEmployee_Click(object sender,EventArgs e)
        {
            if (!RequireSectionPermission("employees"))
                return;
            var digits=txtEmployeeMobile.Text.Trim();
            if(digits.Length!=10||string.IsNullOrWhiteSpace(txtEmployeeName.Text)){lblMessage.Text="Enter a 10-digit Mobile Number and full name.";return;}
            int selectedRoleId;
            if (!int.TryParse(ddlEmployeeRole.SelectedValue, out selectedRoleId))
            { lblMessage.CssClass="error";lblMessage.Text="Select an active role.";return; }
            string selectedRoleName = Convert.ToString(Database.Scalar(
                "SELECT RoleName FROM dbo.Roles WHERE RoleId=@RoleId AND IsActive=1",
                new SqlParameter("@RoleId", selectedRoleId)));
            if (string.IsNullOrEmpty(selectedRoleName))
            { lblMessage.CssClass="error";lblMessage.Text="Select an active role.";return; }
            bool isSuperAdmin = IsCurrentSuperAdmin();
            if (string.Equals(selectedRoleName,"SuperAdmin",StringComparison.OrdinalIgnoreCase) && !isSuperAdmin)
            { lblMessage.CssClass="error";lblMessage.Text="Only a SuperAdmin can assign the SuperAdmin role.";return; }
            int editedUserId;
            if (!string.IsNullOrEmpty(hfEmployeeId.Value) &&
                int.TryParse(hfEmployeeId.Value, out editedUserId))
            {
                string currentRoleName = Convert.ToString(Database.Scalar(
                    @"SELECT r.RoleName FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                      WHERE u.UserId=@UserId",
                    new SqlParameter("@UserId", editedUserId)));
                if (string.Equals(currentRoleName,"SuperAdmin",StringComparison.OrdinalIgnoreCase) && !isSuperAdmin)
                { lblMessage.CssClass="error";lblMessage.Text="Only a SuperAdmin can change a SuperAdmin account.";return; }
            }
            if(string.IsNullOrEmpty(hfEmployeeId.Value))
            {
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    int employeeSerialNo;
                    using (var serialCommand = new SqlCommand(
                        "SELECT ISNULL(MAX(EmployeeSerialNo), 0) + 1 FROM dbo.Users WITH (TABLOCKX, HOLDLOCK)",
                        connection, transaction))
                    {
                        employeeSerialNo = Convert.ToInt32(serialCommand.ExecuteScalar());
                    }

                    int userId;
                    using (var insertCommand = new SqlCommand(
                        @"INSERT INTO dbo.Users(EmployeeSerialNo,MobileNumber,PasswordHash,RoleId,FullName,Email,IsActive)
                          VALUES(@EmployeeSerialNo,@Mobile,@Password,@RoleId,@Name,@Email,1);
                          SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        connection, transaction))
                    {
                        insertCommand.Parameters.Add("@EmployeeSerialNo", SqlDbType.Int).Value = employeeSerialNo;
                        insertCommand.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = digits;
                        insertCommand.Parameters.Add("@Password", SqlDbType.VarChar, 200).Value = Guid.NewGuid().ToString("N");
                        insertCommand.Parameters.Add("@RoleId", SqlDbType.Int).Value = Convert.ToInt32(ddlEmployeeRole.SelectedValue);
                        insertCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtEmployeeName.Text.Trim();
                        insertCommand.Parameters.Add("@Email", SqlDbType.VarChar, 150).Value = txtEmployeeEmail.Text.Trim();
                        userId = Convert.ToInt32(insertCommand.ExecuteScalar());
                    }

                    var values = ReadAuditValues(connection, transaction,
                        @"SELECT u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
                          FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                          WHERE u.UserId=@Id", userId);
                    AuditLogger.Write(connection, transaction, Context, "CREATE", "Employee",
                        userId.ToString(), "Employee account created.", null, values, true, null);
                    transaction.Commit();
                }
            }
            else
            {
                int userId=Convert.ToInt32(hfEmployeeId.Value);
                using(var connection=Database.OpenConnection())
                using(var transaction=connection.BeginTransaction())
                {
                    var before=ReadAuditValues(connection,transaction,
                        @"SELECT u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
                          FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                          WHERE u.UserId=@Id",userId);
                    if (isSuperAdmin &&
                        string.Equals(Convert.ToString(before["RoleName"]),"SuperAdmin",StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(selectedRoleName,"SuperAdmin",StringComparison.OrdinalIgnoreCase) &&
                        CountActiveSuperAdmins(connection,transaction) <= 1)
                    {
                        transaction.Rollback();
                        lblMessage.CssClass="error";
                        lblMessage.Text="The last active SuperAdmin account cannot be demoted.";
                        return;
                    }
                    using(var update=new SqlCommand(
                        "UPDATE Users SET MobileNumber=@Mobile,RoleId=@RoleId,FullName=@Name,Email=@Email,UpdatedAt=SYSUTCDATETIME() WHERE UserId=@Id",
                        connection,transaction))
                    {
                        update.Parameters.Add("@Mobile",SqlDbType.VarChar,10).Value=digits;
                        update.Parameters.Add("@RoleId",SqlDbType.Int).Value=Convert.ToInt32(ddlEmployeeRole.SelectedValue);
                        update.Parameters.Add("@Name",SqlDbType.NVarChar,150).Value=txtEmployeeName.Text.Trim();
                        update.Parameters.Add("@Email",SqlDbType.VarChar,150).Value=(object)txtEmployeeEmail.Text.Trim()??DBNull.Value;
                        update.Parameters.Add("@Id",SqlDbType.Int).Value=userId;
                        if(update.ExecuteNonQuery()!=1)throw new InvalidOperationException("The employee could not be updated.");
                    }
                    var after=ReadAuditValues(connection,transaction,
                        @"SELECT u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
                          FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                          WHERE u.UserId=@Id",userId);
                    AuditLogger.Write(connection,transaction,Context,"UPDATE","Employee",userId.ToString(),
                        "Employee account updated.",before,after,true,null);
                    transaction.Commit();
                }
            }
            hfEmployeeId.Value="";txtEmployeeMobile.Text="";txtEmployeeName.Text="";txtEmployeeEmail.Text="";
            lblMessage.CssClass="success";lblMessage.Text="Employee saved.";LoadEmployees();
        }
        protected void gvEmployees_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (!RequireSectionPermission("employees"))
                return;
            if(e.CommandName!="EditEmployee" && e.CommandName!="ToggleEmployee") return;
            int id=Convert.ToInt32(e.CommandArgument);
            if(e.CommandName=="EditEmployee")
            {
                var r=Database.Table("SELECT * FROM Users WHERE UserId=@Id",new SqlParameter("@Id",id)).Rows[0];
                string roleName = Convert.ToString(Database.Scalar(
                    "SELECT RoleName FROM Roles WHERE RoleId=@RoleId",
                    new SqlParameter("@RoleId", r["RoleId"])));
                if (string.Equals(roleName,"SuperAdmin",StringComparison.OrdinalIgnoreCase) && !IsCurrentSuperAdmin())
                {
                    lblMessage.CssClass="error";
                    lblMessage.Text="Only a SuperAdmin can edit a SuperAdmin account.";
                    return;
                }
                hfEmployeeId.Value=id.ToString();txtEmployeeMobile.Text=Convert.ToString(r["MobileNumber"]);txtEmployeeName.Text=Convert.ToString(r["FullName"]);txtEmployeeEmail.Text=Convert.ToString(r["Email"]);ddlEmployeeRole.SelectedValue=Convert.ToString(r["RoleId"]);
            }
            if(e.CommandName=="ToggleEmployee")
            {
                if(id==Security.CurrentUserId())
                {
                    lblMessage.CssClass="error";
                    lblMessage.Text="You cannot deactivate your own account.";
                    return;
                }
                using(var connection=Database.OpenConnection())
                using(var transaction=connection.BeginTransaction())
                {
                    var before=ReadAuditValues(connection,transaction,
                        @"SELECT u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
                          FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId=@Id",id);
                    if(!IsCurrentSuperAdmin() &&
                       string.Equals(Convert.ToString(before["RoleName"]),"SuperAdmin",StringComparison.OrdinalIgnoreCase))
                    {
                        transaction.Rollback();
                        lblMessage.CssClass="error";
                        lblMessage.Text="Only a SuperAdmin can change another SuperAdmin account.";
                        return;
                    }
                    if (string.Equals(Convert.ToString(before["RoleName"]),"SuperAdmin",StringComparison.OrdinalIgnoreCase) &&
                        Convert.ToBoolean(before["IsActive"]) && CountActiveSuperAdmins(connection,transaction) <= 1)
                    {
                        transaction.Rollback();
                        lblMessage.CssClass="error";
                        lblMessage.Text="The last active SuperAdmin account cannot be deactivated.";
                        return;
                    }
                    using(var update=new SqlCommand(
                        "UPDATE Users SET IsActive=CASE WHEN IsActive=1 THEN 0 ELSE 1 END,UpdatedAt=SYSUTCDATETIME() WHERE UserId=@Id",
                        connection,transaction))
                    {
                        update.Parameters.Add("@Id",SqlDbType.Int).Value=id;
                        if(update.ExecuteNonQuery()!=1)throw new InvalidOperationException("The employee status could not be changed.");
                    }
                    var after=ReadAuditValues(connection,transaction,
                        @"SELECT u.EmployeeSerialNo,u.FullName,u.MobileNumber,u.Email,r.RoleName,u.IsActive
                          FROM dbo.Users u INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId=@Id",id);
                    AuditLogger.Write(connection,transaction,Context,"STATUS_CHANGE","Employee",id.ToString(),
                        "Employee active status changed.",before,after,true,null);
                    transaction.Commit();
                }
                LoadEmployees();
            }
        }

        static bool IsCurrentSuperAdmin()
        {
            return Security.CurrentRole() == "SuperAdmin" &&
                Security.HasPermission("User.Manage");
        }

        static int CountActiveSuperAdmins(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(
                @"SELECT COUNT(*)
                  FROM dbo.Users u WITH (TABLOCKX,HOLDLOCK)
                  INNER JOIN dbo.Roles r ON r.RoleId=u.RoleId
                  WHERE u.IsActive=1 AND r.RoleName='SuperAdmin' AND r.IsActive=1",
                connection, transaction))
                return Convert.ToInt32(command.ExecuteScalar());
        }

        static void BindPagedGrid(System.Web.UI.WebControls.GridView grid,
            System.Web.UI.WebControls.Label summary, DataTable data)
        {
            int pageCount=Math.Max(1,(int)Math.Ceiling((double)data.Rows.Count/grid.PageSize));
            if(grid.PageIndex>=pageCount)grid.PageIndex=pageCount-1;
            grid.DataSource=data;
            grid.DataBind();
            summary.Text=data.Rows.Count==0
                ? "No records found."
                : "Page "+(grid.PageIndex+1)+" of "+pageCount+" | "+data.Rows.Count+" total records";
        }

        static System.Collections.Generic.Dictionary<string,object> ReadAuditValues(
            SqlConnection connection, SqlTransaction transaction, string sql, int id)
        {
            using(var command=new SqlCommand(sql,connection,transaction))
            {
                command.Parameters.Add("@Id",SqlDbType.Int).Value=id;
                using(var reader=command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if(!reader.Read())throw new InvalidOperationException("The record could not be found for auditing.");
                    var values=new System.Collections.Generic.Dictionary<string,object>();
                    for(int i=0;i<reader.FieldCount;i++)
                        values[reader.GetName(i)]=reader.IsDBNull(i)?null:reader.GetValue(i);
                    return values;
                }
            }
        }

        static object DbValue(object value)
        {
            return string.IsNullOrEmpty(Convert.ToString(value))?DBNull.Value:value;
        }

        static object AuditValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
