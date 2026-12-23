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

            // A spreadsheet can run a cell that starts with one of these
            // as a formula, so mark it as text.
            if (name.Length > 0 && "=+-@\t\r".Contains(name[0]))
                name = "'" + name;

            buffer.AppendLine($"{order.Id},\"{name}\",{order.OrderDate:O},{order.TotalAmount.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        return buffer.ToString();
    }
}
