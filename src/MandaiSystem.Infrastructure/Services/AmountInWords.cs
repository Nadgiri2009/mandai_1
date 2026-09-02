namespace MandaiSystem.Infrastructure.Services
{
    // Indian numbering (Lakh/Crore) amount-in-words converter. Pure function,
    // no external dependency, no hardcoded sample amounts.
    public static class AmountInWords
    {
        static readonly string[] Ones = { "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine",
            "Ten", "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
        static readonly string[] Tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

        public static string Convert(decimal amount)
        {
            long rupees = (long)Math.Floor(amount);
            int paise = (int)Math.Round((amount - rupees) * 100);
            string words = ConvertInteger(rupees) + " Rupees";
            if (paise > 0) words += " and " + ConvertInteger(paise) + " Paise";
            return words + " Only";
        }

        static string ConvertInteger(long n)
        {
            if (n == 0) return "Zero";
            var parts = new List<string>();
            long crore = n / 10000000; n %= 10000000;
            long lakh = n / 100000; n %= 100000;
            long thousand = n / 1000; n %= 1000;
            long hundred = n / 100; n %= 100;

            if (crore > 0) parts.Add(ConvertTwoDigitBlock(crore) + " Crore");
            if (lakh > 0) parts.Add(ConvertTwoDigitBlock(lakh) + " Lakh");
            if (thousand > 0) parts.Add(ConvertTwoDigitBlock(thousand) + " Thousand");
            if (hundred > 0) parts.Add(Ones[hundred] + " Hundred");
            if (n > 0) parts.Add(ConvertTwoDigitBlock(n));

            return string.Join(" ", parts);
        }

        static string ConvertTwoDigitBlock(long n)
        {
            if (n < 20) return Ones[n];
            return Tens[n / 10] + (n % 10 > 0 ? " " + Ones[n % 10] : "");
        }
    }
}
