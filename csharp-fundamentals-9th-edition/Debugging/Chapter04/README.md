# AverageDebug

Remove (double) from the average assignment to reproduce the book's wrong result, 2. Restore the cast and confirm 2.5. Break on the assignment, inspect total/count in Watch, then step and inspect average.

In Visual Studio open AverageDebug.csproj, choose Debug configuration, and use F9, F5, F10, F11, Shift+F11, and Shift+F5 as the chapter explains. In VS Code open this folder with C# Dev Kit, use Run and Debug, and inspect VARIABLES, WATCH, and CALL STACK. Stop before editing, save, and start a fresh run. These experiments are separate from StudentTracker.

## One more bug

You got 2.5. Now try a different bug. These scores add up to 21, but this loop prints 15. Which line would you change?

```csharp
int[] scores = [6, 7, 8];
int sum = 0;
for (int i = 1; i < scores.Length; i++)
    sum += scores[i];
Console.WriteLine(sum);
```

[Check your answer and try two more bugs on unQbd](https://www.unqbd.com/book/csharp-fundamentals-ninth-edition?practice=spot-the-bug). Sign in with a free account and choose **Spot the bug in C#** to save your result.
