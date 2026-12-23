// Creating the Database
using var db = new SchoolContext();
db.Database.EnsureCreated();

// Adding and Reading Data
db.Students.Add(new Student { Name = "Maria", Score = 95 });
db.Students.Add(new Student { Name = "Ben", Score = 87 });
db.SaveChanges();

var students = db.Students.ToList();

foreach (var s in students)
{
    Console.WriteLine($"{s.Id}: {s.Name} - {s.Score}");
}

// Using LINQ with EF Core
var topStudents = db.Students
    .Where(s => s.Score >= 90)
    .OrderByDescending(s => s.Score)
    .ToList();

foreach (var s in topStudents)
{
    Console.WriteLine($"{s.Name} - {s.Score}");
}

// Updating and Deleting Data
var student = db.Students.First();
student.Score = 98;
db.SaveChanges();

db.Students.Remove(student);
db.SaveChanges();
