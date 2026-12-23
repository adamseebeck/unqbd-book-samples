using System.Text;
using Microsoft.AspNetCore.Mvc.Formatters;

public class CsvOutputFormatter : TextOutputFormatter
{
    public CsvOutputFormatter()
    {
        SupportedMediaTypes.Add("text/csv");
        SupportedEncodings.Add(Encoding.UTF8);
    }

    protected override bool CanWriteType(Type? type)
    {
        return typeof(IEnumerable<OrderDto>).IsAssignableFrom(type);
    }

    public override async Task WriteResponseBodyAsync(
        OutputFormatterWriteContext context,
        Encoding selectedEncoding)
    {
        var response = context.HttpContext.Response;

        if (context.Object is IEnumerable<OrderDto> orders)
        {
            await response.WriteAsync(ConvertToCsv(orders), selectedEncoding);
        }
    }

    public static string ConvertToCsv(IEnumerable<OrderDto> orders)
    {
        var buffer = new StringBuilder();
        buffer.AppendLine("Id,CustomerName,OrderDate,TotalAmount");

        foreach (var order in orders)
        {
            // Quote the name, because it can contain a comma
            var name = order.CustomerName.Replace("\"", "\"\"");
            // Stop a spreadsheet from running the name as a formula
            if (name.Length > 0 && "=+-@\t\r".Contains(name[0]))
                name = "'" + name;

            buffer.AppendLine(FormattableString.Invariant($"{order.Id},\"{name}\",{order.OrderDate:O},{order.TotalAmount}"));
        }

        return buffer.ToString();
    }
}
