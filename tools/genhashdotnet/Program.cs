// See https://aka.ms/new-console-template for more information
using System;
using BCrypt.Net;

Console.WriteLine("Enter password to hash:");
var pwd = args.Length > 0 ? args[0] : Console.ReadLine() ?? string.Empty;
var hash = BCrypt.Net.BCrypt.HashPassword(pwd);
Console.WriteLine(hash);
