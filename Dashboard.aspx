<%@ Page Language="C#" MasterPageFile="~/Site.master" AutoEventWireup="true" CodeBehind="Dashboard.aspx.cs" Inherits="MandaiSystem.Dashboard" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <h1>Dashboard</h1>
    <p class="muted">Live collection figures, computed from issued receipts.</p>
    <div class="kpis">
        <div class="kpi"><span>Today's Collection</span><strong><asp:Literal ID="ltToday" runat="server" /></strong></div>
        <div class="kpi"><span>Monthly Collection</span><strong><asp:Literal ID="ltMonth" runat="server" /></strong></div>
        <div class="kpi"><span>Cash Collection</span><strong><asp:Literal ID="ltCash" runat="server" /></strong></div>
        <div class="kpi"><span>Online Collection</span><strong><asp:Literal ID="ltOnline" runat="server" /></strong></div>
        <div class="kpi"><span>Total Receipts (MTD)</span><strong><asp:Literal ID="ltCount" runat="server" /></strong></div>
        <div class="kpi"><span>Pending Payments</span><strong><asp:Literal ID="ltPending" runat="server" /></strong></div>
    </div>
    <div class="grid">
        <div class="card"><h2>Employee-wise Collection (MTD)</h2>
            <asp:Literal runat="server" ID="ltEmployeeChart" />
            <asp:GridView runat="server" ID="gvEmployees" Visible="false" AutoGenerateColumns="false" CssClass="table-wrap" OnRowDataBound="gvEmployees_RowDataBound">
                <Columns>
                    <asp:BoundField DataField="EmployeeName" HeaderText="Employee" />
                    <asp:TemplateField HeaderText="Collection"><ItemTemplate>
                        <div class="collection-bar">
                            <span><asp:Literal runat="server" ID="ltEmployeeAmount" /></span>
                            <div class="bar-track"><asp:Literal runat="server" ID="ltEmployeeBar" /></div>
                        </div>
                    </ItemTemplate></asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
        <div class="card"><h2>Market-wise Collection (MTD)</h2>
            <asp:Literal runat="server" ID="ltMarketChart" />
            <asp:GridView runat="server" ID="gvMarkets" Visible="false" AutoGenerateColumns="false" CssClass="table-wrap" OnRowDataBound="gvMarkets_RowDataBound">
                <Columns>
                    <asp:BoundField DataField="MarketName" HeaderText="Market" />
                    <asp:TemplateField HeaderText="Collection"><ItemTemplate>
                        <div class="collection-bar market-bar">
                            <span><asp:Literal runat="server" ID="ltMarketAmount" /></span>
                            <div class="bar-track"><asp:Literal runat="server" ID="ltMarketBar" /></div>
                        </div>
                    </ItemTemplate></asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </div>
    <div class="card">
        <h2>Recent Transactions</h2>
        <div class="table-wrap">
            <asp:GridView runat="server" ID="gvRecent" AutoGenerateColumns="false" AllowPaging="true" PageSize="10" OnPageIndexChanging="gvRecent_PageIndexChanging">
                <Columns>
                    <asp:TemplateField HeaderText="Sr. No."><ItemTemplate>
                        <%# ((gvRecent.PageIndex * gvRecent.PageSize) + Container.DataItemIndex + 1).ToString() %>
                    </ItemTemplate></asp:TemplateField>
                    <asp:BoundField DataField="ReceiptNumber" HeaderText="Receipt No." />
                    <asp:BoundField DataField="IssueDate" HeaderText="Date" DataFormatString="{0:dd-MM-yyyy}" />
                    <asp:BoundField DataField="CustomerName" HeaderText="Customer" />
                    <asp:BoundField DataField="MarketName" HeaderText="Market" />
                    <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="PaymentMode" HeaderText="Mode" />
                    <asp:BoundField DataField="Status" HeaderText="Status" />
                </Columns>
            </asp:GridView>
        </div>
    </div>
</asp:Content>
