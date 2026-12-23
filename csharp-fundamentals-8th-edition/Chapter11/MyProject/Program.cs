using MyProject.Models;
using MyProject.Services;

Person person = new Person { Name = "Maria" };
GreetingService service = new GreetingService();
service.Greet(person);
