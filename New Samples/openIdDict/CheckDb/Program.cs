using Microsoft.Data.Sqlite;
using System;

var db = @"D:\github\csharp\New Samples\openIdDict\src\AuthServer\openiddict.db";
using var conn = new SqliteConnection($"Data Source={db}");
conn.Open();

Console.WriteLine("=== Scopes ===");
var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT Name FROM OpenIddictScopes";
using (var r = cmd.ExecuteReader())
    while (r.Read()) Console.WriteLine("  " + r.GetString(0));

Console.WriteLine("\n=== Applications ===");
cmd.CommandText = "SELECT ClientId, Permissions FROM OpenIddictApplications";
using (var r = cmd.ExecuteReader())
    while (r.Read())
    {
        Console.WriteLine("  ClientId    : " + r.GetString(0));
        Console.WriteLine("  Permissions : " + r.GetString(1));
    }
