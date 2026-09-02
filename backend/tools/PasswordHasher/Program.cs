using BCrypt.Net;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: dotnet run --project tools/PasswordHasher -- <password>");
    Environment.Exit(1);
}

Console.WriteLine(BCrypt.Net.BCrypt.HashPassword(args[0]));
