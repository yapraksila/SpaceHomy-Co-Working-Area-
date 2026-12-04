
using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ourwebpage.Helpers
{
    public static class CardValidator
    {
        // Validates the cardholder's name.
        public static bool IsValidCardHolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            return Regex.IsMatch(
                name.Trim(),
                @"^[\p{L}][\p{L} .'\-]{2,99}$"
            );
        }

        // Validates card number using the Luhn algorithm.
        public static bool IsValidCardNumber(string cardNumber)
        {
            if (string.IsNullOrWhiteSpace(cardNumber))
                return false;

            var digits = new string(
                cardNumber.Where(char.IsDigit).ToArray()
            );

            if (digits.Length < 13 || digits.Length > 19)
                return false;

            int sum = 0;
            bool alternate = false;

            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';

                if (alternate)
                {
                    n *= 2;

                    if (n > 9)
                        n -= 9;
                }

                sum += n;
                alternate = !alternate;
            }

            return sum % 10 == 0;
        }

        // Validates expiry date in MM/YY format.
        public static bool IsValidExpiry(string expiryDate)
        {
            if (string.IsNullOrWhiteSpace(expiryDate))
                return false;

            var match = Regex.Match(
                expiryDate.Trim(),
                @"^(0[1-9]|1[0-2])\s*/\s*(\d{2})$"
            );

            if (!match.Success)
                return false;

            int month = int.Parse(
                match.Groups[1].Value,
                CultureInfo.InvariantCulture
            );

            int year = 2000 + int.Parse(
                match.Groups[2].Value,
                CultureInfo.InvariantCulture
            );

            var firstOfNextMonth =
                new DateTime(year, month, 1).AddMonths(1);

            return firstOfNextMonth > DateTime.Now &&
                   year <= DateTime.Now.Year + 20;
        }

        // Validates expiry date using month and year.
        public static bool IsValidExpiry(int month, int year)
        {
            if (month < 1 || month > 12)
                return false;

            if (year < 100)
                year += 2000;

            var now = DateTime.Now;

            if (year < now.Year)
                return false;

            if (year == now.Year && month < now.Month)
                return false;

            return year <= now.Year + 20;
        }

        // Validates CVV (3 or 4 digits).
        public static bool IsValidCvv(string cvv)
        {
            if (string.IsNullOrWhiteSpace(cvv))
                return false;

            return Regex.IsMatch(cvv.Trim(), @"^\d{3,4}$");
        }
    }
}
