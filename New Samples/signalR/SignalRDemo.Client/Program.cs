using Microsoft.AspNetCore.SignalR.Client;

// SignalR is a real-time communication framework for ASP.NET that allows servers to push updates to connected clients instantly without requiring the client to continuously poll the server.
// It is commonly used for features like live chat, notifications, dashboards, collaborative applications, and real-time data updates.
var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5000/chathub")
    .WithAutomaticReconnect()
    .Build();

connection.On<string, string>("ReceiveMessage", (user, message) =>
{
    Console.WriteLine($"[{user}]: {message}");
});

await connection.StartAsync();
Console.WriteLine("Connected. Type your name:");
var name = Console.ReadLine() ?? "Anonymous";

Console.WriteLine("Start chatting (type 'exit' to quit):");
while (true)
{
    var input = Console.ReadLine();
    if (input == "exit") break;
    await connection.InvokeAsync("SendMessage", name, input);
}

await connection.StopAsync();
