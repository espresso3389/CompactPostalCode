# Compact Postal Code DB for C#

日本郵便の `utf_ken_all.csv` から、郵便番号検索用の小さなC#実装を生成する実験的なプロジェクトです。

2026/6/4時点では、このプロジェクトによって生成される `CompactPostalCode.dll` のサイズは、2.5MB程度です。

元データのCSVを実行時に読むのではなく、生成済みの [PostalAddressDb.cs](PostalAddressDb.cs) に圧縮済みデータと検索ロジックを埋め込みます。実行時の主な公開APIは `PostalAddressDb.TryGetAddress` だけです。

## データソース

入力データは日本郵便が配布している UTF-8 版の全国一括CSVです。

```text
https://www.post.japanpost.jp/service/search/zipcode/download/utf/zip/utf_ken_all.zip
```

ローカルにCSVが存在しない場合、生成器はこのZIPをダウンロードし、ZIP内のCSVを指定パスに展開してから生成します。

CSVとZIPは生成元データなので、リポジトリには含めない想定です。`.gitignore` でも `*.csv` と `*.zip` を除外しています。

## 使い方

ビルド:

```powershell
dotnet build CompactPostalCode.csproj -c Release
```

郵便番号検索:

```powershell
dotnet run --project CompactPostalCode.csproj -c Release -- 1000001
dotnet run --project CompactPostalCode.csproj -c Release -- 060-0000
```

引数なしで実行すると、サンプル検索と簡易ベンチマークを実行します。

```powershell
dotnet run --project CompactPostalCode.csproj -c Release --no-build
```

## DB生成

通常は次のどちらかを使います。

```powershell
dotnet run --project CompactPostalCode.csproj -- generate
dotnet run --project Generator.csproj
```

既定値は次の通りです。

```text
csvPath    = utf_ken_all.csv
outputPath = PostalAddressDb.cs
```

CSVパスと出力先を明示する場合:

```powershell
dotnet run --project CompactPostalCode.csproj -- generate utf_ken_all.csv PostalAddressDb.cs
dotnet run --project Generator.csproj -- utf_ken_all.csv PostalAddressDb.cs
```

`csvPath` が存在しない場合は、日本郵便のZIPをダウンロードしてCSVを展開します。

既存のCSVがあっても最新のZIPをダウンロードし直す場合:

```powershell
dotnet run --project CompactPostalCode.csproj -- generate-latest
dotnet run --project Generator.csproj -- --latest
```

常に最新のZIPをダウンロードし直してから、`PostalAddressDb.cs` とReleaseビルド成果物を生成する場合:

```powershell
./build-latest.ps1
```

```sh
./build-latest.sh
```

これらのスクリプトは `utf_ken_all.zip` と `utf_ken_all.csv` を作業ディレクトリに上書き作成し、続けて `Generator.csproj` と `CompactPostalCode.csproj` を実行します。
これらのスクリプト自体はダウンロードやZIP展開の詳細を持たず、生成APIの `--latest` 指定に委譲します。

## 公開API

[PostalAddressDb.cs](PostalAddressDb.cs) は生成ファイルです。利用側が直接使う想定のAPIは次の通りです。

```csharp
public static bool TryGetAddress(string postalCode, out string address)
public static bool TryGetAddress(int postalCode, out string address)
public static bool TryGetAddressInfo(string postalCode, out AddressInfo addressInfo)
public static bool TryGetAddressInfo(int postalCode, out AddressInfo addressInfo)
```

生成元のメタデータも公開します。

```csharp
public const string SourceUrl
public static DateTimeOffset? SourceLastModified { get; }
```

`SourceLastModified` は、生成時に日本郵便のZIPをダウンロードした場合にHTTPレスポンスの `Last-Modified` ヘッダーから取得したUTC日時です。ローカルCSVをそのまま使い、ダウンロードが発生しなかった場合は `null` になります。

`string` 版は `1000001` と `100-0001` の両方を受け付けます。7桁以外、数字とハイフン以外を含む入力は `false` になります。

`AddressInfo` は次の値を持つ `readonly record struct` です。

```csharp
public readonly record struct AddressInfo(
    string PostalCode,
    string Prefecture,
    string City,
    string Town)
{
    public string Address { get; }
}
```

`PostalCode` はハイフンなし7桁に正規化されます。`Town` は「以下に掲載がない場合」など、町域として返す値がない場合に空文字になることがあります。`Address` は `Prefecture + City + Town` です。

戻り値が `true` の場合、`address` には都道府県 + 市区町村 + 町域が入ります。例:

```text
1000001 -> 東京都千代田区千代田
0600000 -> 北海道札幌市中央区
```

## 生成処理の概要

[PostalAddressGenerator.cs](PostalAddressGenerator.cs) がCSVを読み、次の列を使います。

```text
2: 郵便番号
6: 都道府県
7: 市区町村
8: 町域
```

町域は一部の既知サフィックスを削ります。

```text
（...
以下に掲載がない場合
```

同じ文字列は単語表に一度だけ格納し、各郵便番号レコードは `都道府県ID, 市区町村ID, 町域ID` を参照します。

## 内部フォーマット

生成後の [PostalAddressDb.cs](PostalAddressDb.cs) は、次のデータを持ちます。

```text
Words               string    単語表。NUL区切りの住所文字列
WordOffsets         ushort[]  Words 内の単語開始位置。15bit x 2 で1つのintを表現
Records             byte[]    郵便番号順の差分レコード。可変長整数
BlockCodes          ushort[]  各ブロック先頭の郵便番号
BlockPositions      ushort[]  各ブロック先頭の Records 位置
BlockPrevCodes      ushort[]  各ブロック直前の復元済み郵便番号
BlockPrevPrefs      ushort[]  各ブロック直前の都道府県ID
BlockPrevCities     ushort[]  各ブロック直前の市区町村ID
BlockPrevTowns      ushort[]  各ブロック直前の町域ID
```

ブロックサイズは `64` です。検索時は `BlockCodes` を二分探索し、該当ブロック内だけを `Records` から順に復元します。

`Records` は4値の差分列です。

```text
postalCodeDelta, prefIdDelta, cityIdDelta, townIdDelta
```

郵便番号は昇順なので非負の可変長整数です。ID差分は負になるため ZigZag エンコードした可変長整数です。

## 実装上の方針

- 実行時にCSVを読みません。
- 実行時に全件辞書を構築しません。
- 検索時に復元するのは1ブロック分だけです。
- 住所文字列は結果として返す1件分だけ生成します。
- 生成ファイルは手編集せず、[PostalAddressGenerator.cs](PostalAddressGenerator.cs) から再生成します。

## プロジェクト構成

```text
CompactPostalCode.csproj  サンプル実行、検索、generate コマンドを含む本体
Generator.csproj          生成専用の小さなエントリポイント
Program.cs                本体CLI
GenerateMain.cs           生成専用CLI
PostalAddressGenerator.cs CSV取得、CSV解析、DBソース生成
PostalAddressDb.cs        生成済みDBと検索ロジック
```

## 検証

現在の簡易確認コマンド:

```powershell
dotnet build CompactPostalCode.csproj -c Release
dotnet build Generator.csproj -c Release
dotnet run --project CompactPostalCode.csproj -c Release --no-build
```

`Program.cs` の引数なし実行では、3件のサンプル検索と30万回の簡易検索ベンチマークを実行します。これは厳密な性能測定ではなく、変更時に大きな退行がないかを見るための目安です。
