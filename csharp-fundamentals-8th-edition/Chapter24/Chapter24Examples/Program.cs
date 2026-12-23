// Understanding Partial Classes
User user = new User { Name = "Maria" };
user.Greet();

// Introducing Partial Constructors
Product product = new Product("Desk", 200);

// Understanding Events
Alarm alarm = new();
alarm.AlarmTriggered += OnAlarmTriggered;
alarm.Trigger();

void OnAlarmTriggered(object? sender, EventArgs e)
{
    Console.WriteLine("The alarm handler received the event.");
}

// Modern Event Patterns
Thermostat thermostat = new();
thermostat.TemperatureChanged += (s, e) =>
    Console.WriteLine($"New temperature: {e.NewTemperature}");
thermostat.SetTemperature(21.5);

Doorbell doorbell = new();
doorbell.Rang += () => Console.WriteLine("Someone is at the door."); // Prints New subscriber.
doorbell.Press(); // Prints Someone is at the door.

public class Alarm
{
    public event EventHandler? AlarmTriggered;

    public void Trigger()
    {
        Console.WriteLine("Alarm triggered!");
        AlarmTriggered?.Invoke(this, EventArgs.Empty);
    }
}

public class TemperatureChangedEventArgs : EventArgs
{
    public double NewTemperature { get; }
    public TemperatureChangedEventArgs(double temp) => NewTemperature = temp;
}

public class Thermostat
{
    public event EventHandler<TemperatureChangedEventArgs>? TemperatureChanged;

    public void SetTemperature(double value)
    {
        Console.WriteLine($"Temperature set to {value}");
        TemperatureChanged?.Invoke(this, new TemperatureChangedEventArgs(value));
    }
}
