public static class DateTimeExtensions
{
    extension(DateTime date)
    {
        public int DaysUntilWeekend => 6 - (int)date.DayOfWeek;
    }
}
