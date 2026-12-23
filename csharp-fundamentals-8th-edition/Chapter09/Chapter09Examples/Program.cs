// Chapter 9: Inheritance and Polymorphism
// The code that runs comes first. The classes are at the end of the file.

Console.WriteLine("--- Creating a Derived Class ---");
Dog myDog = new Dog();
myDog.Name = "Buddy";
myDog.Eat();
myDog.Bark();
Console.WriteLine();

Console.WriteLine("--- Using virtual and override ---");
Animal animal = new Cat { Name = "Luna" };
animal.Speak(); // Output: Luna says: Meow!
Console.WriteLine();

Console.WriteLine("--- Understanding Polymorphism ---");
List<Animal> animals = new List<Animal>
{
    new Dog { Name = "Buddy" },
    new Cat { Name = "Luna" }
};

foreach (var a in animals)
{
    a.Speak();
}
Console.WriteLine();

Console.WriteLine("--- Using the new Keyword ---");
Bird bird = new Bird { Name = "Kiwi" };
bird.Eat();

Animal sameBird = bird;
sameBird.Eat(); // The base class version runs
Console.WriteLine();

// This version of Cat is in PurringCat.cs, because one program cannot
// define two classes with the same full name.
Console.WriteLine("--- Accessing the Base Class ---");
Animal purringCat = new PurringVersion.Cat { Name = "Luna" };
purringCat.Speak();

class Animal
{
    public string Name { get; set; } = string.Empty;

    public void Eat()
    {
        Console.WriteLine($"{Name} is eating.");
    }

    public virtual void Speak()
    {
        Console.WriteLine($"{Name} makes a sound.");
    }
}

class Dog : Animal
{
    public void Bark()
    {
        Console.WriteLine($"{Name} says: Woof!");
    }
}

class Cat : Animal
{
    public override void Speak()
    {
        Console.WriteLine($"{Name} says: Meow!");
    }
}

class Bird : Animal
{
    public new void Eat()
    {
        Console.WriteLine($"{Name} pecks at food.");
    }
}
