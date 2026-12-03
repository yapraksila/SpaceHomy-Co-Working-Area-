using System;
using System.Linq;

namespace ourwebpage.Helpers
{
    public static class CardValidator
    {
        public static bool IsValidCardNumber(string cardNumber)
        {
            if (string.IsNullOrWhiteSpace(cardNumber))
                return false;

            var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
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

        public static bool IsValidExpiry(int month, int year)
        {
            if (month < 1 || month > 12)
                return false;

            if (year < 100)
                year += 2000;

            var now = DateTime.UtcNow;
            if (year < now.Year)
                return false;

            if (year == now.Year && month < now.Month)
                return false;

            return true;
        }

        public static bool IsValidCvv(string cvv)
        {
            if (string.IsNullOrWhiteSpace(cvv))
                return false;

            var digits = new string(cvv.Where(char.IsDigit).ToArray());
            return digits.Length == 3 || digits.Length == 4;
        }
    }
}
