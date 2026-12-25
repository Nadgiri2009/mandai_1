using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;

public static class ReceiptPdfGenerator
{
    const int RasterWidth = 464;
    const int MarginPixels = 16;
    const int VerificationQrSize = 180;
    const double PaperWidthPoints = 58d * 72d / 25.4d;

    public static byte[] Generate(DataRow receipt)
    {
        using (var regular = new Font("Arial", 20, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var bold = new Font("Arial", 20, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var title = new Font("Arial", 27, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var measureBitmap = new Bitmap(1, 1))
        using (var measure = Graphics.FromImage(measureBitmap))
        {
            measure.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            int contentWidth = RasterWidth - MarginPixels * 2;
            var lines = BuildLines(receipt, regular, bold, title);
            var rendered = new List<RenderedLine>();
            byte[] verificationQrImage = GetVerificationQrImage(receipt);
            int height = MarginPixels +
                (verificationQrImage == null ? 0 : VerificationQrSize + 12);

            foreach (ReceiptLine line in lines)
            {
                if (line.Separator)
                {
                    height += 18;
                    rendered.Add(new RenderedLine(null, null, false));
                    continue;
                }

                foreach (string part in Wrap(measure, line.Text, line.Font, contentWidth))
                {
                    int lineHeight = (int)Math.Ceiling(line.Font.GetHeight(measure)) + 7;
                    rendered.Add(new RenderedLine(part, line.Font, line.Center));
                    height += lineHeight;
                }
            }
            height += MarginPixels;

            using (var bitmap = new Bitmap(RasterWidth, height, PixelFormat.Format24bppRgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var jpeg = new MemoryStream())
            {
                graphics.Clear(Color.White);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                int y = MarginPixels;
                if (verificationQrImage != null)
                {
                    using (var qrStream = new MemoryStream(verificationQrImage))
                    using (var qrBitmap = new Bitmap(qrStream))
                    {
                        graphics.DrawImage(qrBitmap,
                            (RasterWidth - VerificationQrSize) / 2,
                            y,
                            VerificationQrSize,
                            VerificationQrSize);
                    }
                    y += VerificationQrSize + 12;
                }

                foreach (RenderedLine line in rendered)
                {
                    if (line.Text == null)
                    {
                        y += 6;
                        graphics.DrawLine(Pens.Black, MarginPixels, y, RasterWidth - MarginPixels, y);
                        y += 12;
                        continue;
                    }

                    int lineHeight = (int)Math.Ceiling(line.Font.GetHeight(graphics)) + 7;
                    var bounds = new RectangleF(MarginPixels, y, contentWidth, lineHeight + 2);
                    using (var format = new StringFormat(StringFormat.GenericTypographic))
                    {
                        format.Alignment = line.Center ? StringAlignment.Center : StringAlignment.Near;
                        format.LineAlignment = StringAlignment.Near;
                        graphics.DrawString(line.Text, line.Font, Brushes.Black, bounds, format);
                    }
                    y += lineHeight;
                }

                bitmap.Save(jpeg, ImageFormat.Jpeg);
                return CreatePdf(jpeg.ToArray(), RasterWidth, height);
            }
        }
    }

    static List<ReceiptLine> BuildLines(DataRow receipt, Font regular, Font bold, Font title)
    {
        var lines = new List<ReceiptLine>();
        lines.Add(new ReceiptLine("MANDAI RECEIPT", title, true, false));
        lines.Add(new ReceiptLine("Receipt: " + Text(receipt, "ReceiptNumber"), bold, false, false));
        lines.Add(new ReceiptLine("Payment date: " + DateText(receipt, "IssueDate"), regular, false, false));
        lines.Add(new ReceiptLine("", regular, false, true));
        lines.Add(new ReceiptLine("Customer: " + Text(receipt, "CustomerName"), regular, false, false));
        lines.Add(new ReceiptLine("Mobile: " + Text(receipt, "MobileNumber"), regular, false, false));
        string ptnNumber = Text(receipt, "PTNNumber");
        if (!string.IsNullOrWhiteSpace(ptnNumber))
            lines.Add(new ReceiptLine("PTN: " + ptnNumber, regular, false, false));
        lines.Add(new ReceiptLine("Market: " + Text(receipt, "MarketName"), regular, false, false));
        lines.Add(new ReceiptLine("Receipt type: " + Text(receipt, "TypeName"), regular, false, false));
        string pethName = JoinLocalizedNames(
            Text(receipt, "PethNameMr"), Text(receipt, "PethNameEn"));
        if (!string.IsNullOrWhiteSpace(pethName))
            lines.Add(new ReceiptLine("Peth: " + pethName, regular, false, false));
        string zoneName = JoinLocalizedNames(
            Text(receipt, "ZoneNameMr"), Text(receipt, "ZoneName"));
        if (!string.IsNullOrWhiteSpace(zoneName))
            lines.Add(new ReceiptLine("Zone: " + zoneName, regular, false, false));

        string validFrom = DateText(receipt, "LicenseValidFrom");
        string validTo = DateText(receipt, "LicenseValidTo");
        bool isPheriParvana = Security.IsPheriParvanaType(Text(receipt, "TypeName"));
        bool isHawker = string.Equals(Text(receipt, "TypeName"), "Hawker", StringComparison.OrdinalIgnoreCase);
        string propertyNumber = string.Equals(Text(receipt, "TypeName"), "Gale", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(Text(receipt, "GaleNoSnapshot"))
            ? Text(receipt, "GaleNoSnapshot")
            : Text(receipt, "OtaGaleNo");
        if (!isPheriParvana && !string.IsNullOrWhiteSpace(propertyNumber))
            lines.Add(new ReceiptLine((isHawker ? "HAWKER/PROPERTY: " : "OTA/GALE: ") +
                propertyNumber, regular, false, false));
        if (string.Equals(Text(receipt, "TypeName"), "Gale", StringComparison.OrdinalIgnoreCase))
        {
            AddOptionalDetail(lines, "Gale location", Text(receipt, "GaleLocationSnapshot"), regular);
            AddOptionalDetail(lines, "Gale owner", Text(receipt, "GaleOwnerSnapshot"), regular);
            AddOptionalDetail(lines, "Owner address", Text(receipt, "OwnerAddressSnapshot"), regular);
            AddOptionalDetail(lines, "Owner mobile", Text(receipt, "OwnerMobileNumberSnapshot"), regular);
            if (receipt.Table.Columns.Contains("GSTRegisteredSnapshot") &&
                receipt["GSTRegisteredSnapshot"] != DBNull.Value)
            {
                bool gstRegistered = Convert.ToBoolean(receipt["GSTRegisteredSnapshot"]);
                lines.Add(new ReceiptLine("GST registered: " + (gstRegistered ? "Yes" : "No"),
                    regular, false, false));
                if (gstRegistered)
                    AddOptionalDetail(lines, "GSTIN", Text(receipt, "GSTINSnapshot"), regular);
            }
            AddOptionalDetail(lines, "Rent type", Text(receipt, "RentTypeSnapshot"), regular);
            if (receipt.Table.Columns.Contains("RentAmountSnapshot") &&
                receipt["RentAmountSnapshot"] != DBNull.Value)
                lines.Add(new ReceiptLine("Applicable rent: Rs. " +
                    Money(receipt, "RentAmountSnapshot"), regular, false, false));
        }
        if (isPheriParvana)
        {
            string applicantAddress = Text(receipt, "ApplicantAddress").Replace("\r", " ").Replace("\n", " ");
            if (!string.IsNullOrWhiteSpace(applicantAddress))
                lines.Add(new ReceiptLine("Applicant address: " + applicantAddress, regular, false, false));
            string businessType = Text(receipt, "BusinessType");
            if (!string.IsNullOrWhiteSpace(businessType))
                lines.Add(new ReceiptLine("Business type: " + businessType, regular, false, false));
            if (!string.IsNullOrEmpty(validFrom) && !string.IsNullOrEmpty(validTo))
                lines.Add(new ReceiptLine("Valid: " + validFrom + " to " + validTo, regular, false, false));
            string particulars = Text(receipt, "Particulars");
            if (!string.IsNullOrWhiteSpace(particulars))
                lines.Add(new ReceiptLine("Particulars: " + particulars, regular, false, false));
        }
        else if (!string.IsNullOrEmpty(validFrom) && !string.IsNullOrEmpty(validTo))
        {
            lines.Add(new ReceiptLine("Valid: " + validFrom + " to " + validTo, regular, false, false));
        }

        lines.Add(new ReceiptLine("Collected by: " + Text(receipt, "EmployeeName"), regular, false, false));
        lines.Add(new ReceiptLine("Payment mode: " + Text(receipt, "PaymentMode"), regular, false, false));
        AddOptionalDetail(lines, "Transaction ID",
            Text(receipt, "GatewayPaymentId").Length > 0
                ? Text(receipt, "GatewayPaymentId")
                : Text(receipt, "TransactionId"), regular);
        AddOptionalDetail(lines, "Gateway order ID", Text(receipt, "GatewayOrderId"), regular);
        string paymentStatus = Text(receipt, "Status");
        if (receipt.Table.Columns.Contains("RemainingPendingAmount") &&
            receipt["RemainingPendingAmount"] != DBNull.Value &&
            Convert.ToDecimal(receipt["RemainingPendingAmount"]) > 0m)
            paymentStatus = "Partially paid";
        lines.Add(new ReceiptLine("Status: " + paymentStatus, regular, false, false));
        lines.Add(new ReceiptLine("", regular, false, true));
        lines.Add(new ReceiptLine("Base: Rs. " + Money(receipt, "BaseAmount"), regular, false, false));
        if (isHawker)
            lines.Add(new ReceiptLine("GST: Not applicable", regular, false, false));
        else
        {
            lines.Add(new ReceiptLine("CGST: Rs. " + Money(receipt, "CGSTAmount"), regular, false, false));
            lines.Add(new ReceiptLine("SGST: Rs. " + Money(receipt, "SGSTAmount"), regular, false, false));
        }
        lines.Add(new ReceiptLine("Parvana fee: Rs. " + Money(receipt, "ParvanaFeeAmount"), regular, false, false));
        if (receipt.Table.Columns.Contains("PreviousPendingAmount") &&
            receipt["PreviousPendingAmount"] != DBNull.Value &&
            Convert.ToDecimal(receipt["PreviousPendingAmount"]) > 0m)
            lines.Add(new ReceiptLine("Previous outstanding: Rs. " + Money(receipt, "PreviousPendingAmount"),
                regular, false, false));
        if (receipt.Table.Columns.Contains("PreviousAmountPaid") &&
            receipt["PreviousAmountPaid"] != DBNull.Value &&
            Convert.ToDecimal(receipt["PreviousAmountPaid"]) > 0m)
            lines.Add(new ReceiptLine("Previously paid: Rs. " + Money(receipt, "PreviousAmountPaid"),
                regular, false, false));
        lines.Add(new ReceiptLine("Current amount: Rs. " + Money(receipt, "CurrentAmount"), regular, false, false));
        lines.Add(new ReceiptLine("TOTAL PAYABLE: Rs. " + Money(receipt, "TotalPayableAmount"), bold, false, false));
        lines.Add(new ReceiptLine("RECEIVED THIS PAYMENT: Rs. " + Money(receipt, "AmountReceived"), regular, false, false));
        lines.Add(new ReceiptLine("REMAINING BALANCE: Rs. " + Money(receipt, "RemainingPendingAmount"), bold, false, false));
        lines.Add(new ReceiptLine("", regular, false, true));
        lines.Add(new ReceiptLine("Amount in words:", bold, false, false));
        lines.Add(new ReceiptLine(Text(receipt, "AmountInWords"), regular, false, false));
        if (isPheriParvana)
        {
            lines.Add(new ReceiptLine("", regular, false, true));
            lines.Add(new ReceiptLine(
                "Notice: Morning 6:00 AM to 11:00 AM, Evening 4:00 PM to 10:00 PM. Apart from these hours, all handcarts must be kept at their respective residences in accordance with Section 386(2).",
                regular, false, false));
        }
        return lines;
    }

    static void AddOptionalDetail(List<ReceiptLine> lines, string label, string value, Font font)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add(new ReceiptLine(label + ": " + value, font, false, false));
    }

    static string JoinLocalizedNames(string marathi, string english)
    {
        if (string.IsNullOrWhiteSpace(marathi)) return english ?? "";
        if (string.IsNullOrWhiteSpace(english)) return marathi;
        return marathi + " / " + english;
    }

    static byte[] GetVerificationQrImage(DataRow receipt)
    {
        return receipt.Table.Columns.Contains("VerificationQrImage") &&
            receipt["VerificationQrImage"] != DBNull.Value
            ? (byte[])receipt["VerificationQrImage"]
            : null;
    }

    static List<string> Wrap(Graphics graphics, string value, Font font, int width)
    {
        var wrapped = new List<string>();
        string text = (value ?? "").Replace("\r", "").Trim();
        if (text.Length == 0)
        {
            wrapped.Add("");
            return wrapped;
        }

        using (var format = new StringFormat(StringFormat.GenericTypographic))
        {
            string line = "";
            foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string wordToAppend = line.Length == 0 ? word : " " + word;
                string candidate = line + wordToAppend;
                if (line.Length > 0 && MeasureWidth(graphics, candidate, font, format) > width)
                {
                    wrapped.Add(line);
                    line = "";
                    wordToAppend = word;
                }

                foreach (char character in wordToAppend)
                {
                    candidate = line.Length == 0 ? character.ToString() : line + character;
                    if (line.Length > 0 && MeasureWidth(graphics, candidate, font, format) > width)
                    {
                        wrapped.Add(line);
                        line = character.ToString();
                    }
                    else
                    {
                        line = candidate;
                    }
                }
            }
            if (line.Length > 0)
                wrapped.Add(line);
        }
        return wrapped;
    }

    static float MeasureWidth(Graphics graphics, string text, Font font, StringFormat format)
    {
        return graphics.MeasureString(text, font, int.MaxValue, format).Width;
    }

    static byte[] CreatePdf(byte[] jpeg, int imageWidth, int imageHeight)
    {
        double pageHeight = imageHeight * PaperWidthPoints / imageWidth;
        using (var output = new MemoryStream())
        {
            WriteAscii(output, "%PDF-1.4\n");
            output.WriteByte((byte)'%');
            output.WriteByte(0xE2);
            output.WriteByte(0xE3);
            output.WriteByte(0xCF);
            output.WriteByte(0xD3);
            WriteAscii(output, "\n");

            var offsets = new long[6];
            offsets[1] = WriteObject(output, 1, "<< /Type /Catalog /Pages 2 0 R >>");
            offsets[2] = WriteObject(output, 2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            offsets[3] = WriteObject(output, 3,
                string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.###} {1:0.###}] /Resources << /XObject << /Im0 4 0 R >> >> /Contents 5 0 R >>",
                    PaperWidthPoints, pageHeight));

            offsets[4] = output.Position;
            WriteAscii(output, "4 0 obj\n");
            WriteAscii(output, string.Format(CultureInfo.InvariantCulture,
                "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                imageWidth, imageHeight, jpeg.Length));
            output.Write(jpeg, 0, jpeg.Length);
            WriteAscii(output, "\nendstream\nendobj\n");

            string content = string.Format(CultureInfo.InvariantCulture,
                "q\n{0:0.###} 0 0 {1:0.###} 0 0 cm\n/Im0 Do\nQ\n",
                PaperWidthPoints, pageHeight);
            byte[] contentBytes = Encoding.ASCII.GetBytes(content);
            offsets[5] = output.Position;
            WriteAscii(output, "5 0 obj\n");
            WriteAscii(output, "<< /Length " + contentBytes.Length.ToString(CultureInfo.InvariantCulture) + " >>\nstream\n");
            output.Write(contentBytes, 0, contentBytes.Length);
            WriteAscii(output, "endstream\nendobj\n");

            long crossReferenceOffset = output.Position;
            WriteAscii(output, "xref\n0 6\n0000000000 65535 f \n");
            for (int i = 1; i < offsets.Length; i++)
                WriteAscii(output, offsets[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
            WriteAscii(output, "trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n");
            WriteAscii(output, crossReferenceOffset.ToString(CultureInfo.InvariantCulture));
            WriteAscii(output, "\n%%EOF\n");
            return output.ToArray();
        }
    }

    static long WriteObject(Stream output, int objectNumber, string body)
    {
        long offset = output.Position;
        WriteAscii(output, objectNumber.ToString(CultureInfo.InvariantCulture) + " 0 obj\n");
        WriteAscii(output, body);
        WriteAscii(output, "\nendobj\n");
        return offset;
    }

    static void WriteAscii(Stream output, string value)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(value);
        output.Write(bytes, 0, bytes.Length);
    }

    static string Text(DataRow row, string column)
    {
        if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return "";
        return Convert.ToString(row[column]).Trim();
    }

    static string Money(DataRow row, string column)
    {
        if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return "0.00";
        return Convert.ToDecimal(row[column]).ToString("N2");
    }

    static string DateText(DataRow row, string column)
    {
        if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            return "";
        return Convert.ToDateTime(row[column]).ToString("dd-MM-yyyy");
    }

    sealed class ReceiptLine
    {
        public readonly string Text;
        public readonly Font Font;
        public readonly bool Center;
        public readonly bool Separator;

        public ReceiptLine(string text, Font font, bool center, bool separator)
        {
            Text = text;
            Font = font;
            Center = center;
            Separator = separator;
        }
    }

    sealed class RenderedLine
    {
        public readonly string Text;
        public readonly Font Font;
        public readonly bool Center;

        public RenderedLine(string text, Font font, bool center)
        {
            Text = text;
            Font = font;
            Center = center;
        }
    }
}
