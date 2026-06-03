var csvPath = args.Length >= 1 ? args[0] : "utf_ken_all.csv";
var outputPath = args.Length >= 2 ? args[1] : "PostalAddressDb.cs";
PostalAddressGenerator.Generate(csvPath, outputPath);
