using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace MandaiSystem
{
    public partial class Masters : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Security.CurrentRole() != "SuperAdmin" && Security.CurrentRole() != "Admin")
            { Response.Redirect("~/Dashboard.aspx"); return; }
            if (!IsPostBack)
            {
                LoadMarkets();
                LoadTypes();
                LoadGst();
                LoadEmployees();
                LoadOtaGaleFee();
                var section = Request.QueryString["section"];
                if (!string.IsNullOrEmpty(section) &&
                    (section == "markets" || section == "types" || section == "gst" ||
                     section == "ota-gale-fee" || section == "employees"))
                    ddlSection.SelectedValue = section;
                else
                    ddlSection.SelectedValue = "employees";
                ShowPanel();
            }
        }

        void ShowPanel()
        {
            pnlMarkets.Visible = ddlSection.SelectedValue == "markets";
            pnlTypes.Visible = ddlSection.SelectedValue == "types";
            pnlGst.Visible = ddlSection.SelectedValue == "gst";
            pnlOtaGaleFee.Visible = ddlSection.SelectedValue == "ota-gale-fee";
            pnlEmployees.Visible = ddlSection.SelectedValue == "employees";
        }
        protected void ddlSection_SelectedIndexChanged(object sender, EventArgs e) { ShowPanel(); }

        void LoadOtaGaleFee()
        {
            object fee = Database.Scalar(
                "SELECT ParvanaFeeAmount FROM OtaGaleParvanaConfiguration WHERE ConfigurationId=1");
            if (fee == null || fee == DBNull.Value)
                throw new InvalidOperationException("The OTA/Gale Parvana fee has not been configured in the database.");
            txtOtaGaleFee.Text = Convert.ToDecimal(fee).ToString("0.00", CultureInfo.InvariantCulture);
            LoadOtaGaleFeeHistory();
        }

        void LoadOtaGaleFeeHistory()
        {
            gvOtaGaleFeeHistory.DataSource = Database.Table(
                @"SELECT ROW_NUMBER() OVER (ORDER BY h.ChangedAt DESC,h.HistoryId DESC) AS SerialNumber,
                         h.PreviousFeeAmount,h.NewFeeAmount,h.ChangedAt,
                         COALESCE(u.FullName,u.MobileNumber,'Unknown') AS ChangedByName
                  FROM OtaGaleParvanaFeeHistory h
                  LEFT JOIN Users u ON u.UserId=h.ChangedBy
                  ORDER BY h.ChangedAt DESC,h.HistoryId DESC");
            gvOtaGaleFeeHistory.DataBind();
        }

        protected void btnSaveOtaGaleFee_Click(object sender, EventArgs e)
        {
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
                using (var connection = Database.OpenConnection())
                using (var transaction = connection.BeginTransaction())
                {
                    decimal previousFee;
                    using (var read = new SqlCommand(
                        "SELECT ParvanaFeeAmount FROM OtaGaleParvanaConfiguration WITH (UPDLOCK,HOLDLOCK) WHERE ConfigurationId=1",
                        connection, transaction))
                    {
                        object current = read.ExecuteScalar();
                        if (current == null || current == DBNull.Value)
                            throw new InvalidOperationException("The OTA/Gale Parvana fee has not been configured in the database.");
                        previousFee = Convert.ToDecimal(current);
                    }

                    changed = previousFee != fee;
                    if (changed)
                    {
                        using (var update = new SqlCommand(
                            @"UPDATE OtaGaleParvanaConfiguration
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
                            @"INSERT INTO OtaGaleParvanaFeeHistory(PreviousFeeAmount,NewFeeAmount,ChangedBy)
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
                    }
                    transaction.Commit();
                }

                lblMessage.CssClass = "success";
                lblMessage.Text = changed
                    ? "OTA/Gale Parvana fee saved and change recorded."
                    : "The fee is unchanged; no history entry was added.";
                LoadOtaGaleFee();
            }
            catch (Exception ex)
            {
                lblMessage.CssClass = "error";
                lblMessage.Text = "Could not save the OTA/Gale Parvana fee: " + ex.Message;
            }
        }

        void LoadMarkets()
        {
            gvMarkets.DataSource = Database.Table("SELECT * FROM Markets ORDER BY MarketName");
            gvMarkets.DataBind();
        }
        protected void btnSaveMarket_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMarketCode.Text) || string.IsNullOrWhiteSpace(txtMarketName.Text))
            { lblMessage.Text="Market code and name are required."; return; }
            if (string.IsNullOrEmpty(hfMarketId.Value))
                Database.Execute(
                    @"INSERT INTO Markets(MarketCode,MarketName,MarketNameMr,Address,Ward,IsActive)
                      VALUES(@Code,@Name,@NameMr,@Address,@Ward,1)",
                    new SqlParameter("@Code",txtMarketCode.Text.Trim().ToUpperInvariant()),
                    new SqlParameter("@Name",txtMarketName.Text.Trim()),
                    new SqlParameter("@NameMr",(object)txtMarketNameMr.Text.Trim()),
                    new SqlParameter("@Address",(object)txtAddress.Text.Trim()),
                    new SqlParameter("@Ward",(object)txtWard.Text.Trim()));
            else
                Database.Execute(
                    @"UPDATE Markets SET MarketCode=@Code,MarketName=@Name,MarketNameMr=@NameMr,
                      Address=@Address,Ward=@Ward WHERE MarketId=@Id",
                    new SqlParameter("@Code",txtMarketCode.Text.Trim().ToUpperInvariant()),
                    new SqlParameter("@Name",txtMarketName.Text.Trim()),
                    new SqlParameter("@NameMr",(object)txtMarketNameMr.Text.Trim()),
                    new SqlParameter("@Address",(object)txtAddress.Text.Trim()),
                    new SqlParameter("@Ward",(object)txtWard.Text.Trim()),
                    new SqlParameter("@Id",hfMarketId.Value));
            hfMarketId.Value=""; txtMarketCode.Text=""; txtMarketName.Text=""; txtMarketNameMr.Text=""; txtAddress.Text=""; txtWard.Text="";
            lblMessage.CssClass="success"; lblMessage.Text="Market saved.";
            LoadMarkets();
        }
        protected void gvMarkets_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            int id=Convert.ToInt32(e.CommandArgument);
            if(e.CommandName=="EditMarket")
            {
                var r=Database.Table("SELECT * FROM Markets WHERE MarketId=@Id",new SqlParameter("@Id",id)).Rows[0];
                hfMarketId.Value=id.ToString(); txtMarketCode.Text=Convert.ToString(r["MarketCode"]); txtMarketName.Text=Convert.ToString(r["MarketName"]);
                txtMarketNameMr.Text=Convert.ToString(r["MarketNameMr"]); txtAddress.Text=Convert.ToString(r["Address"]); txtWard.Text=Convert.ToString(r["Ward"]);
            }
            if(e.CommandName=="DeleteMarket")
            {
                try { Database.Execute("DELETE FROM Markets WHERE MarketId=@Id",new SqlParameter("@Id",id)); LoadMarkets(); }
                catch(Exception ex){lblMessage.Text="Could not delete market: "+ex.Message;}
            }
        }

        void LoadTypes()
        { gvTypes.DataSource=Database.Table("SELECT * FROM ReceiptTypes ORDER BY TypeName"); gvTypes.DataBind(); }
        protected void btnSaveType_Click(object sender,EventArgs e)
        {
            decimal baseAmount,cgst,sgst;
            decimal? fixedBase=decimal.TryParse(txtFixedBase.Text,out baseAmount)?(decimal?)baseAmount:null;
            decimal? fixedCgst=decimal.TryParse(txtFixedCgst.Text,out cgst)?(decimal?)cgst:null;
            decimal? fixedSgst=decimal.TryParse(txtFixedSgst.Text,out sgst)?(decimal?)sgst:null;
            if(string.IsNullOrEmpty(hfTypeId.Value))
                Database.Execute("INSERT INTO ReceiptTypes(TypeName,IsActive,FixedBaseAmount,FixedCGSTAmount,FixedSGSTAmount) VALUES(@Name,1,@Base,@CGST,@SGST)",
                    new SqlParameter("@Name",txtTypeName.Text.Trim()),new SqlParameter("@Base",(object)fixedBase??DBNull.Value),new SqlParameter("@CGST",(object)fixedCgst??DBNull.Value),new SqlParameter("@SGST",(object)fixedSgst??DBNull.Value));
            else
                Database.Execute("UPDATE ReceiptTypes SET TypeName=@Name,FixedBaseAmount=@Base,FixedCGSTAmount=@CGST,FixedSGSTAmount=@SGST WHERE ReceiptTypeId=@Id",
                    new SqlParameter("@Name",txtTypeName.Text.Trim()),new SqlParameter("@Base",(object)fixedBase??DBNull.Value),new SqlParameter("@CGST",(object)fixedCgst??DBNull.Value),new SqlParameter("@SGST",(object)fixedSgst??DBNull.Value),new SqlParameter("@Id",hfTypeId.Value));
            hfTypeId.Value=""; txtTypeName.Text=""; txtFixedBase.Text=""; txtFixedCgst.Text=""; txtFixedSgst.Text="";
            lblMessage.CssClass="success";lblMessage.Text="Receipt type saved.";LoadTypes();
        }
        protected void gvTypes_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if(e.CommandName!="EditType")return;
            int id=Convert.ToInt32(e.CommandArgument);var r=Database.Table("SELECT * FROM ReceiptTypes WHERE ReceiptTypeId=@Id",new SqlParameter("@Id",id)).Rows[0];
            hfTypeId.Value=id.ToString();txtTypeName.Text=Convert.ToString(r["TypeName"]);txtFixedBase.Text=r["FixedBaseAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedBaseAmount"]).ToString("0.00");txtFixedCgst.Text=r["FixedCGSTAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedCGSTAmount"]).ToString("0.00");txtFixedSgst.Text=r["FixedSGSTAmount"]==DBNull.Value?"":Convert.ToDecimal(r["FixedSGSTAmount"]).ToString("0.00");
        }

        void LoadGst()
        {
            ddlGstMarket.Items.Clear();ddlGstMarket.Items.Add(new System.Web.UI.WebControls.ListItem("Global",""));
            foreach(DataRow r in Database.Table("SELECT MarketId,MarketName FROM Markets WHERE IsActive=1 ORDER BY MarketName").Rows)
                ddlGstMarket.Items.Add(new System.Web.UI.WebControls.ListItem(Convert.ToString(r["MarketName"]),Convert.ToString(r["MarketId"])));
            gvGst.DataSource=Database.Table(@"SELECT COALESCE(m.MarketName,'Global') AS MarketName,g.CGSTPercent,g.SGSTPercent,g.ParvanaFeeAmount,g.EffectiveFrom
                                              FROM GSTConfiguration g LEFT JOIN Markets m ON m.MarketId=g.MarketId ORDER BY g.EffectiveFrom DESC");
            gvGst.DataBind();
        }
        protected void btnSaveGst_Click(object sender,EventArgs e)
        {
            decimal cgst,sgst,fee;DateTime effective;
            if(!decimal.TryParse(txtCgst.Text,out cgst)||!decimal.TryParse(txtSgst.Text,out sgst)||!decimal.TryParse(txtParvana.Text,out fee)||!DateTime.TryParse(txtEffective.Text,out effective))
            {lblMessage.Text="Enter valid GST values and effective date.";return;}
            object marketId=string.IsNullOrEmpty(ddlGstMarket.SelectedValue)?(object)DBNull.Value:ddlGstMarket.SelectedValue;
            Database.Execute("INSERT INTO GSTConfiguration(MarketId,CGSTPercent,SGSTPercent,ParvanaFeeAmount,EffectiveFrom) VALUES(@MarketId,@CGST,@SGST,@Parvana,@Effective)",
                new SqlParameter("@MarketId",marketId),new SqlParameter("@CGST",cgst),new SqlParameter("@SGST",sgst),new SqlParameter("@Parvana",fee),new SqlParameter("@Effective",effective));
            lblMessage.CssClass="success";lblMessage.Text="GST configuration saved.";LoadGst();
        }

        void LoadEmployees()
        {
            gvEmployees.DataSource=Database.Table(@"SELECT u.UserId,u.FullName,u.MobileNumber,u.IsActive,r.RoleName
                                                    FROM Users u INNER JOIN Roles r ON r.RoleId=u.RoleId ORDER BY u.FullName");
            gvEmployees.DataBind();
            ddlEmployeeRole.DataSource=Database.Table("SELECT RoleId,RoleName FROM Roles WHERE IsActive=1 ORDER BY RoleName");
            ddlEmployeeRole.DataTextField="RoleName";ddlEmployeeRole.DataValueField="RoleId";ddlEmployeeRole.DataBind();
        }
        protected void btnSaveEmployee_Click(object sender,EventArgs e)
        {
            var digits=txtEmployeeMobile.Text.Trim();
            if(digits.Length!=10||string.IsNullOrWhiteSpace(txtEmployeeName.Text)){lblMessage.Text="Enter a 10-digit Mobile Number and full name.";return;}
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

                    using (var insertCommand = new SqlCommand(
                        @"INSERT INTO dbo.Users(EmployeeSerialNo,MobileNumber,PasswordHash,RoleId,FullName,Email,IsActive)
                          VALUES(@EmployeeSerialNo,@Mobile,@Password,@RoleId,@Name,@Email,1)",
                        connection, transaction))
                    {
                        insertCommand.Parameters.Add("@EmployeeSerialNo", SqlDbType.Int).Value = employeeSerialNo;
                        insertCommand.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = digits;
                        insertCommand.Parameters.Add("@Password", SqlDbType.VarChar, 200).Value = Guid.NewGuid().ToString("N");
                        insertCommand.Parameters.Add("@RoleId", SqlDbType.Int).Value = Convert.ToInt32(ddlEmployeeRole.SelectedValue);
                        insertCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = txtEmployeeName.Text.Trim();
                        insertCommand.Parameters.Add("@Email", SqlDbType.VarChar, 150).Value = txtEmployeeEmail.Text.Trim();
                        insertCommand.ExecuteNonQuery();
                    }

                    transaction.Commit();
                }
            }
            else
            {
                Database.Execute("UPDATE Users SET MobileNumber=@Mobile,RoleId=@RoleId,FullName=@Name,Email=@Email,UpdatedAt=SYSUTCDATETIME() WHERE UserId=@Id",
                    new SqlParameter("@Mobile",digits),new SqlParameter("@RoleId",ddlEmployeeRole.SelectedValue),new SqlParameter("@Name",txtEmployeeName.Text.Trim()),new SqlParameter("@Email",(object)txtEmployeeEmail.Text.Trim()),new SqlParameter("@Id",hfEmployeeId.Value));
            }
            hfEmployeeId.Value="";txtEmployeeMobile.Text="";txtEmployeeName.Text="";txtEmployeeEmail.Text="";
            lblMessage.CssClass="success";lblMessage.Text="Employee saved.";LoadEmployees();
        }
        protected void gvEmployees_RowCommand(object sender,System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if(e.CommandName!="EditEmployee")return;
            int id=Convert.ToInt32(e.CommandArgument);var r=Database.Table("SELECT * FROM Users WHERE UserId=@Id",new SqlParameter("@Id",id)).Rows[0];
            hfEmployeeId.Value=id.ToString();txtEmployeeMobile.Text=Convert.ToString(r["MobileNumber"]);txtEmployeeName.Text=Convert.ToString(r["FullName"]);txtEmployeeEmail.Text=Convert.ToString(r["Email"]);ddlEmployeeRole.SelectedValue=Convert.ToString(r["RoleId"]);
        }
    }
}
