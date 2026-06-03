using System.Diagnostics;

if (args.Length >= 1 && args.Length <= 3 && args[0] == "generate")
{
    var csvPath = args.Length >= 2 ? args[1] : "utf_ken_all.csv";
    var outputPath = args.Length >= 3 ? args[2] : "PostalAddressDb.cs";
    PostalAddressGenerator.Generate(csvPath, outputPath);
    return;
}

if (args.Length >= 1 && args.Length <= 3 && args[0] == "generate-latest")
{
    var csvPath = args.Length >= 2 ? args[1] : "utf_ken_all.csv";
    var outputPath = args.Length >= 3 ? args[2] : "PostalAddressDb.cs";
    PostalAddressGenerator.GenerateLatest(csvPath, outputPath);
    return;
}

foreach (var postalCode in args.Length == 0 ? ["0600000", "1000001", "9040000"] : args)
{
    if (PostalAddressDb.TryGetAddressInfo(postalCode, out var info))
    {
        Console.WriteLine($"{postalCode}: True {info.PostalCode} {info.Prefecture} {info.City} {info.Town}");
    }
    else
    {
        Console.WriteLine($"{postalCode}: False");
    }
}

if (args.Length == 0)
{
    const int iterations = 100_000;
    var sw = Stopwatch.StartNew();
    for (var i = 0; i < iterations; i++)
    {
        PostalAddressDb.TryGetAddress("1000001", out _);
        PostalAddressDb.TryGetAddress("0600000", out _);
        PostalAddressDb.TryGetAddress("9040000", out _);
    }

    sw.Stop();
    Console.WriteLine($"{iterations * 3:N0} lookups: {sw.ElapsedMilliseconds} ms");
}
