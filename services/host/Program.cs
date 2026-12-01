using System.Reflection;

var apps = new (string Name, Assembly Assembly, int Port)[]
{
    ("identity", typeof(Ayence.Identity.Marker).Assembly, 5103),
    ("library", typeof(Ayence.Library.Marker).Assembly, 5101),
    ("learning", typeof(Ayence.Learning.Marker).Assembly, 5102),
    ("gateway", typeof(Ayence.Gateway.Marker).Assembly, 8080),
};

var runs = apps.Select(a => Task.Run(async () =>
{
    string[] args = [$"--urls=http://+:{a.Port}", $"--contentRoot={Path.Combine(AppContext.BaseDirectory, "settings", a.Name)}"];
    if (a.Assembly.EntryPoint!.Invoke(null, [args]) is Task running) await running;
    throw new InvalidOperationException($"{a.Name} stopped");
})).ToList();

var first = await Task.WhenAny(runs);
Console.Error.WriteLine($"ayence host: {first.Exception?.GetBaseException().Message ?? "an app stopped"}; exiting");
return 1;
