public static class DateTimeExtensions
{
    extension(DateTime date)
    {
        // Sunday is day 0, and it is already the weekend
        public int DaysUntilWeekend =>
            date.DayOfWeek == DayOfWeek.Sunday ? 0 : 6 - (int)date.DayOfWeek;
    }
}
