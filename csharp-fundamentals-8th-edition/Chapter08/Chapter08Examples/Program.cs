// Chapter 8: Classes and Objects
// The code that runs comes first. The classes are at the end of the file.

// The first version of Person has no constructor. It is in FirstPerson.cs, because
// one program cannot define two classes with the same full name.
Console.WriteLine("--- Creating Objects ---");
FirstVersion.Person person1 = new FirstVersion.Person();
person1.Name = "Maria";
person1.Age = 30;
person1.Introduce();
Console.WriteLine();

Console.WriteLine("--- Using Constructors ---");
Person person2 = new Person("David", 25);
person2.Introduce();
Console.WriteLine();

Console.WriteLine("--- Properties and Encapsulation ---");
Car car1 = new Car();
car1.Make = "Toyota";
car1.Model = "Camry";
car1.Year = 2024;
car1.DisplayInfo();
Console.WriteLine();

Console.WriteLine("--- Access Modifiers ---");
Account account = new Account();
account.Deposit(50);
account.Deposit(-10);
Console.WriteLine(account.GetBalance());
Console.WriteLine();

Console.WriteLine("--- Object Initializers ---");
Car car2 = new Car
{
    Make = "Ford",
    Model = "Mustang",
    Year = 2023
};
car2.DisplayInfo();

class Person
{
    public string Name;
    public int Age;

    public Person(string name, int age)
    {
        Name = name;
        Age = age;
    }

    public void Introduce()
    {
        Console.WriteLine($"Hi, my name is {Name} and I am {Age} years old.");
    }
}

class Car
{
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }

    public void DisplayInfo()
    {
        Console.WriteLine($"{Year} {Make} {Model}");
    }
}

class Account
{
    private decimal balance;

    public void Deposit(decimal amount)
    {
        if (amount > 0)
            balance += amount;
    }

    public decimal GetBalance()
    {
        return balance;
    }
}
