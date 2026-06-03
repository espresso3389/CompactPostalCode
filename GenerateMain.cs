var downloadLatest = args.Length >= 1 && args[0] == "--latest";
var offset = downloadLatest ? 1 : 0;
var csvPath = args.Length > offset ? args[offset] : "utf_ken_all.csv";
var outputPath = args.Length > offset + 1 ? args[offset + 1] : "PostalAddressDb.cs";
PostalAddressGenerator.Generate(csvPath, outputPath, downloadLatest);
