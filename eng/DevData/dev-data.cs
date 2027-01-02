#:property TargetFramework=net10.0
#:property PublishAot=false
#:package Microsoft.Data.SqlClient

// Fills the two development databases of this computer with sample data. It uses the real programs and their API, so the
// data follows every rule, and no sample data is part of the product. See README.md.

using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;

Console.OutputEncoding = Encoding.UTF8;
const string CentralUrl = "http://127.0.0.1:5101";
const string BranchUrl = "http://127.0.0.1:5102";
const string AdminName = "admin";
var (root, centralDatabase, branchDatabase) = (string.Empty, string.Empty, string.Empty);
var children = new List<Process>();

try
{
    root = FindRepository();
    centralDatabase = ReadLocalConnection("Central/Central.Api", "CentralDatabase");
    branchDatabase = ReadLocalConnection("Branch/Branch.Api", "BranchDatabase");
    switch (args)
    {
        case []: await CreateAsync(); break;
        case ["reset"]: DropAfterConfirmation(); await CreateAsync(); break;
        case ["device-code"]: await PrintDeviceCodeAsync(); break;
        default: Console.WriteLine("Use: dotnet run eng/DevData/dev-data.cs [reset | device-code]"); return 1;
    }
    return 0;
}
catch (DevDataException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
finally
{
    foreach (var child in children.Where(x => !x.HasExited))
        child.Kill(entireProcessTree: true);
}

async Task CreateAsync()
{
    var password = AskForPassword("Password for all sample users (12 characters or more)");
    if (password.Length < 12)
        throw new DevDataException("The password is too short. Nothing was saved.");
    if (AskForPassword("Repeat the password") != password)
        throw new DevDataException("The passwords do not match. Nothing was saved.");

    Say("Building the solution");
    Run("dotnet", ["build", "SupermarketSystem.sln", "-c", "Debug", "-v", "quiet", "--nologo"], root);
    Say("Creating the two databases");
    Run("dotnet", [Program("Central/Central.Api"), "update-database"], Folder("Central/Central.Api"));
    Run("dotnet", [Program("Branch/Branch.Api"), "update-database"], Folder("Branch/Branch.Api"));
    Run("dotnet", [Program("Central/Central.Api"), "setup"], Folder("Central/Central.Api"),
        input: string.Join('\n', "E-001", "مدير المركز", AdminName, password, password) + "\n");

    Say("Entering the data of Central");
    Start("Central/Central.Api", CentralUrl);
    var central = new Api(CentralUrl);
    await central.SignInAsync(AdminName, password);
    var branchId = await central.CreateAsync("Branches", new { branchCode = "BR01", name = Name("فرع عمّان", "Amman Branch"), timeZoneId = "Asia/Amman" });
    await central.CreateAsync("Branches", new { branchCode = "BR02", name = Name("فرع إربد", "Irbid Branch"), timeZoneId = "Asia/Amman" });
    await GrantRolePermissionsAsync(central);
    var products = await CreateProductsAsync(central);
    await CreateOrderAsync(central, branchId, products);
    await PublishPricesAsync(central, products);
    await CreateEmployeesAsync(central, branchId, password);
    var officeCode = await RegisterDeviceAsync(central, branchId, "OFFICE-01", "جهاز مكتب الفرع", "NetworkDevice");
    var tillCode = await RegisterDeviceAsync(central, branchId, "POS-01", "صندوق 1", "Pos");
    await RegisterDeviceAsync(central, branchId, "POS-02", "صندوق 2", "Pos");

    Say("Connecting the branch to Central");
    var key = (await central.PostAsync($"BranchConnections/{branchId}/keys", new { }))!["key"]!.GetValue<string>();
    SaveBranchKey(key);
    Start("Branch/Branch.Api", BranchUrl);
    var office = new Api(BranchUrl);
    await office.ActivateDeviceAsync(officeCode);
    var till = new Api(BranchUrl);
    await till.ActivateDeviceAsync(tillCode);
    Start("Branch/Branch.Worker");
    await WaitUntilAsync("the employees arrive in the branch", () => office.TrySignInAsync("manager", password));
    await WaitUntilAsync("the products arrive in the branch", async () =>
        (await office.GetAsync("Products?pageSize=1"))!["totalCount"]!.GetValue<int>() == products.Count);

    Say("Entering the stock of the branch");
    await EnterStockAsync(office, products);
    Say("Making a few sales");
    await till.SignInAsync("cashier", password);
    await SellAsync(till, products);

    await WaitUntilAsync("the sales arrive in Central", async () =>
        (await central.GetAsync("CashierShifts?pageSize=1"))!["totalCount"]!.GetValue<int>() == 1);
    Console.WriteLine("""

        Done. Sample users, all with the password that you typed:
          admin      Central administrator
          pricing    Pricing clerk
          manager    Branch manager, branch BR01
          clerk      Inventory clerk, branch BR01
          cashier    Cashier, branch BR01

        Purchase order PO-...-000001 waits to be received in the branch, and one cash difference waits for a review.
        Device POS-02 is free. Get a code for it with: dotnet run eng/DevData/dev-data.cs device-code
        """);
}

async Task PrintDeviceCodeAsync()
{
    Start("Central/Central.Api", CentralUrl);
    var central = new Api(CentralUrl);
    await central.SignInAsync(AdminName, AskForPassword($"Password of '{AdminName}'"));
    var device = (await central.GetAsync("RegisteredDevices?search=POS-02"))!["items"]![0]!["id"]!.GetValue<string>();
    var code = await central.PostAsync($"RegisteredDevices/{device}/activation-code", new { });
    Console.WriteLine($"Activation code of POS-02, valid once and for 30 minutes: {code!["activationCode"]}");
}

static async Task GrantRolePermissionsAsync(Api central)
{
    var byRole = new Dictionary<string, Func<string, bool>>
    {
        ["BRANCH_MANAGER"] = x => x.StartsWith("branch.", StringComparison.Ordinal),
        ["CASHIER"] = x => x is "branch.cashier-shifts.work" or "branch.sales-invoices.create" or "branch.products.view",
        ["INVENTORY_CLERK"] = x => x is "branch.products.view" or "branch.warehouses.view" or "branch.stock.view" or "branch.stock.transfer"
            or "branch.quarantines.create" or "branch.purchase-orders.view" or "branch.purchase-receipts.view" or "branch.purchase-receipts.create",
        ["PRICING_CLERK"] = x => x.StartsWith("central.prices.", StringComparison.Ordinal) || x == "central.products.view"
    };
    var permissions = await central.GetAllAsync("Permissions");
    foreach (var role in await central.GetAllAsync("Roles"))
        if (byRole.TryGetValue(role["roleCode"]!.GetValue<string>(), out var isGranted))
            await central.PutAsync($"Roles/{role["id"]}/permissions", new
            {
                permissionIds = permissions.Where(x => isGranted(x["permissionCode"]!.GetValue<string>())).Select(x => x["id"]!.GetValue<Guid>())
            });
}

static async Task CreateEmployeesAsync(Api central, Guid branchId, string password)
{
    var roles = (await central.GetAllAsync("Roles")).ToDictionary(x => x["roleCode"]!.GetValue<string>(), x => x["id"]!.GetValue<Guid>());
    (string Number, string FullName, string User, string Role)[] employees =
    [
        ("E-002", "سارة العبادي", "pricing", "PRICING_CLERK"), ("E-003", "خالد الزعبي", "manager", "BRANCH_MANAGER"),
        ("E-004", "أحمد الخطيب", "cashier", "CASHIER"), ("E-005", "إيمان حدّاد", "clerk", "INVENTORY_CLERK")
    ];
    foreach (var (number, fullName, user, role) in employees)
    {
        var created = await central.PostAsync("Employees",
            new { employeeNumber = number, fullName, userName = user, roleId = roles[role], branchId });
        // The first password is temporary, so every employee replaces it, as in real use.
        var own = new Api(CentralUrl);
        var temporary = created!["temporaryPassword"]!.GetValue<string>();
        await own.SignInAsync(user, temporary);
        await own.PutAsync("EmployeeAccounts/current/password", new { currentPassword = temporary, newPassword = password });
    }
}

static async Task<List<SampleProduct>> CreateProductsAsync(Api central)
{
    var jordan = await central.CreateAsync("Countries", new { countryCode = "JO", name = Name("الأردن", "Jordan") });
    var brand = await central.CreateAsync("Brands", new { brandCode = "SAMPLE", name = Name("علامة تجريبية", "Sample Brand") });
    var categories = new Dictionary<string, Guid>();
    foreach (var (code, arabic, english) in new[]
        { ("DAIRY", "ألبان وأجبان", "Dairy"), ("DRY", "مواد جافة", "Dry Goods"), ("FRESH", "خضار وفواكه", "Fruit and Vegetables"),
          ("DRINKS", "مشروبات", "Drinks"), ("CLEANING", "منظفات", "Cleaning") })
        categories[code] = await central.CreateAsync("ProductCategories", new { categoryCode = code, name = Name(arabic, english) });

    SampleProduct[] samples =
    [
        new("MILK-1L", "حليب طازج ١ لتر", "Fresh Milk 1 L", "DAIRY", 0.95m, 0.70m, 48, 12), new("LABNEH-500", "لبنة ٥٠٠ غم", "Labneh 500 g", "DAIRY", 1.65m, 1.20m, 30),
        new("CHEESE-KG", "جبنة بيضاء", "White Cheese", "DAIRY", 4.75m, 3.60m, 20, IsWeighed: true), new("RICE-5KG", "أرز بسمتي ٥ كغم", "Basmati Rice 5 kg", "DRY", 7.25m, 5.90m, 40),
        new("SUGAR-2KG", "سكر ٢ كغم", "Sugar 2 kg", "DRY", 1.45m, 1.15m, 60), new("COFFEE-250", "قهوة عربية ٢٥٠ غم", "Arabic Coffee 250 g", "DRY", 3.10m, 2.25m, 35),
        new("TEA-100", "شاي ١٠٠ كيس", "Tea 100 Bags", "DRY", 2.35m, 1.70m, 50), new("TOMATO-KG", "بندورة", "Tomatoes", "FRESH", 0.65m, 0.40m, 85, IsWeighed: true),
        new("BANANA-KG", "موز", "Bananas", "FRESH", 1.10m, 0.80m, 45, IsWeighed: true), new("WATER-1.5L", "مياه معدنية ١٫٥ لتر", "Mineral Water 1.5 L", "DRINKS", 0.35m, 0.20m, 144, 6),
        new("JUICE-1L", "عصير برتقال ١ لتر", "Orange Juice 1 L", "DRINKS", 1.25m, 0.90m, 36), new("SOAP-4", "صابون ٤ قطع", "Soap, 4 Pieces", "CLEANING", 1.335m, 0.95m, 40)
    ];
    for (var index = 0; index < samples.Length; index++)
    {
        var sample = samples[index];
        var unit = sample.IsWeighed
            ? Unit("KG", "كيلو", "Kilogram", "Weight", isBase: true, isWeighed: true, precision: 3)
            : Unit("PCS", "حبة", "Piece", "Piece", isBase: true, isWeighed: false, precision: 0);
        object[] units = sample.PackSize is null ? [unit] : [unit, Unit("BOX", "كرتونة", "Box", "Package", isBase: false, isWeighed: false, precision: 0)];
        sample.Id = await central.CreateAsync("Products", new
        {
            sku = sample.Sku, name = Name(sample.Arabic, sample.English), categoryId = categories[sample.Category], brandId = brand, countryOfOriginId = jordan,
            requiresExpiryTracking = sample.Expires, activate = true, units
        });
        var stored = (await central.GetAsync($"Products/{sample.Id}"))!["units"]!.AsArray();
        sample.UnitId = stored.Single(x => x!["isInventoryBaseUnit"]!.GetValue<bool>())!["id"]!.GetValue<Guid>();
        await central.PostAsync($"Products/{sample.Id}/barcodes",
            new { value = Ean13(200_000_000_000 + index + 1), type = "Ean13", productUnitId = sample.UnitId, isPrimary = true });
        if (sample.PackSize is not { } size)
            continue;
        sample.PackId = stored.Single(x => x!["code"]!.GetValue<string>() == "BOX")!["id"]!.GetValue<Guid>();
        await central.PostAsync($"Products/{sample.Id}/unit-conversions",
            new { fromProductUnitId = sample.PackId, toProductUnitId = sample.UnitId, conversionFactor = size, effectiveFromUtc = DateTime.UtcNow.Date });
    }
    return [.. samples];
}

static async Task CreateOrderAsync(Api central, Guid branchId, List<SampleProduct> products)
{
    var supplier = await central.CreateAsync("Suppliers", new { supplierCode = "SUP-001", legalName = "شركة الأغذية التجريبية" });
    await central.PostAsync($"Suppliers/{supplier}/approve", new { });
    var order = await central.CreateAsync("PurchaseOrders", new
    {
        supplierId = supplier, branchId, orderDate = DateOnly.FromDateTime(DateTime.UtcNow),
        lines = products.Where(x => !x.IsWeighed).Take(4)
            .Select(x => new { productId = x.Id, productUnitId = x.UnitId, orderedQuantity = 24, unitPurchasePrice = x.Cost })
    });
    await central.PostAsync($"PurchaseOrders/{order}/approve", new { });
}

static async Task PublishPricesAsync(Api central, List<SampleProduct> products)
{
    var list = await central.CreateAsync("PriceVersions", new
    {
        effectiveFromUtc = DateTime.UtcNow,
        prices = products.Select(x => new { productId = x.Id, productUnitId = x.UnitId, unitPrice = x.Price })
            .Concat(products.Where(x => x.PackId is not null)
                .Select(x => new { productId = x.Id, productUnitId = x.PackId!.Value, unitPrice = decimal.Round(x.Price * x.PackSize!.Value * 0.95m, 2) }))
    });
    await central.PostAsync($"PriceVersions/{list}/approve", new { });
    await central.PostAsync($"PriceVersions/{list}/publish", new { });
}

static async Task<string> RegisterDeviceAsync(Api central, Guid branchId, string code, string name, string type)
    => (await central.PostAsync("RegisteredDevices", new { branchId, deviceCode = code, displayName = name, deviceType = type }))!["activationCode"]!.GetValue<string>();

static async Task EnterStockAsync(Api office, List<SampleProduct> products)
{
    var warehouse = await office.CreateAsync("Warehouses", new { code = "MAIN", name = "المستودع الرئيسي", isDefault = true });
    await office.PostAsync($"Warehouses/{warehouse}/locations", new { code = "FLOOR", name = "صالة البيع", type = "SalesFloor", isSellableLocation = true });
    await office.PostAsync($"Warehouses/{warehouse}/locations", new { code = "BACK", name = "المخزن الخلفي", type = "Backroom", isSellableLocation = false });
    var locations = (await office.GetAsync($"Warehouses/{warehouse}"))!["locations"]!.AsArray()
        .ToDictionary(x => x!["code"]!.GetValue<string>(), x => x!["id"]!.GetValue<Guid>());
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    foreach (var product in products)
    {
        // Two batches with different dates and costs, so that the sale has to choose.
        var half = Math.Floor(product.Stock / 2);
        await office.PostAsync("Stock/opening", new
        {
            productId = product.Id,
            lines = new[]
            {
                new { warehouseLocationId = locations["FLOOR"], quantity = half, unitCost = product.Cost, expiryDate = product.Expires ? today.AddDays(10) : (DateOnly?)null, batchCode = "A" },
                new { warehouseLocationId = locations["FLOOR"], quantity = product.Stock - half, unitCost = product.Cost + 0.05m, expiryDate = product.Expires ? today.AddDays(40) : (DateOnly?)null, batchCode = "B" },
                new { warehouseLocationId = locations["BACK"], quantity = half, unitCost = product.Cost, expiryDate = product.Expires ? today.AddDays(60) : (DateOnly?)null, batchCode = "C" }
            }
        });
    }
}

static async Task SellAsync(Api till, List<SampleProduct> products)
{
    var bySku = products.ToDictionary(x => x.Sku);
    await till.PostAsync("CashierShifts", new { operationId = Guid.NewGuid(), openingCashAmount = 50 });
    (string Sku, decimal Quantity)[][] baskets =
        [[("MILK-1L", 2), ("RICE-5KG", 1)], [("TOMATO-KG", 1.255m), ("BANANA-KG", 0.84m), ("SOAP-4", 1)], [("COFFEE-250", 1), ("SUGAR-2KG", 2), ("WATER-1.5L", 6)]];
    foreach (var basket in baskets)
        await till.PostAsync("SalesInvoices", new
        {
            operationId = Guid.NewGuid(), cashReceivedAmount = 20,
            lines = basket.Select(x => new
            {
                productId = bySku[x.Sku].Id, productUnitId = bySku[x.Sku].UnitId, quantity = x.Quantity, displayedUnitPrice = bySku[x.Sku].Price,
                weightSource = bySku[x.Sku].IsWeighed ? "Scale" : null
            })
        });
    // One dinar less than the drawer should hold, so that Central has a difference to review.
    var sold = 0m;
    foreach (var basket in baskets)
        sold += Math.Round(basket.Sum(x => x.Quantity * bySku[x.Sku].Price), 2, MidpointRounding.AwayFromZero);
    await till.PostAsync("CashierShifts/current/cash-count", new { countedCashAmount = 50 + sold - 1 });
    await till.PostAsync("CashierShifts/current/cash-difference-reason", new { reason = "خطأ في إرجاع الباقي (بيانات تجريبية)" });
}

static object Name(string arabic, string english) => new { arabic, english };

static object Unit(string code, string arabic, string english, string kind, bool isBase, bool isWeighed, int precision)
    => new { code, name = Name(arabic, english), kind, isInventoryBaseUnit = isBase, isSellable = true, isOpenPackAllowed = false, isWeightBased = isWeighed, quantityPrecision = precision };

static string Ean13(long firstTwelveDigits)
{
    var digits = firstTwelveDigits.ToString();
    var sum = digits.Select((x, index) => (x - '0') * (index % 2 == 0 ? 1 : 3)).Sum();
    return digits + (10 - sum % 10) % 10;
}

// The sample data must never reach a real server, so only a LocalDB database of this computer is accepted.
string ReadLocalConnection(string project, string name)
{
    var settings = JsonNode.Parse(File.ReadAllText(Path.Combine(root, "src", project, "appsettings.Development.json")));
    var connection = settings!["ConnectionStrings"]![name]!.GetValue<string>();
    return new SqlConnectionStringBuilder(connection).DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)
        ? connection
        : throw new DevDataException($"{name} is not a LocalDB database. Sample data is only for the development computer.");
}

void DropAfterConfirmation()
{
    var names = new[] { centralDatabase, branchDatabase }.Select(x => new SqlConnectionStringBuilder(x).InitialCatalog).ToArray();
    Console.Write($"This deletes the databases {string.Join(" and ", names)} of this computer. Type 'delete' to continue: ");
    if (Console.ReadLine()?.Trim() != "delete")
        throw new DevDataException("Nothing was deleted.");
    foreach (var (connection, name) in new[] { centralDatabase, branchDatabase }.Zip(names))
    {
        using var server = new SqlConnection(new SqlConnectionStringBuilder(connection) { InitialCatalog = "master" }.ConnectionString);
        server.Open();
        using var command = server.CreateCommand();
        var quoted = $"[{name.Replace("]", "]]")}]";
        command.CommandText = $"IF DB_ID(@name) IS NOT NULL BEGIN ALTER DATABASE {quoted} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {quoted}; END";
        command.Parameters.AddWithValue("@name", name);
        command.ExecuteNonQuery();
    }
}

// The key goes to the user secrets of this computer through the standard input, so it is in no file of the project.
void SaveBranchKey(string key)
    => Run("dotnet", ["user-secrets", "set", "--project", Folder("Branch/Branch.Api")], root,
        input: JsonSerializer.Serialize(new Dictionary<string, string> { ["CentralConnection:BranchKey"] = key }));

void Start(string project, string? url = null)
{
    var process = Process.Start(Child("dotnet", [Program(project)], Folder(project), url))!;
    process.OutputDataReceived += (_, _) => { };
    process.ErrorDataReceived += (_, line) => { if (line.Data is { } text) Console.Error.WriteLine(text); };
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    children.Add(process);
}

void Run(string program, string[] arguments, string folder, string? input = null)
{
    var start = Child(program, arguments, folder, url: null);
    start.RedirectStandardInput = input is not null;
    start.StandardInputEncoding = input is null ? null : new UTF8Encoding(false);
    using var process = Process.Start(start)!;
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEndAsync();
    if (input is not null)
    {
        process.StandardInput.Write(input);
        process.StandardInput.Close();
    }
    process.WaitForExit();
    if (process.ExitCode != 0)
        throw new DevDataException($"'{string.Join(' ', arguments.Select(Path.GetFileName))}' failed.\n{output.Result}\n{errors.Result}\n" +
            "If the databases already have data, use: dotnet run eng/DevData/dev-data.cs reset");
}

ProcessStartInfo Child(string program, string[] arguments, string folder, string? url)
{
    var start = new ProcessStartInfo(program, arguments) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
    start.Environment["ASPNETCORE_ENVIRONMENT"] = start.Environment["DOTNET_ENVIRONMENT"] = "Development";
    // These win over any setting of the terminal, so the children use the databases that were checked above.
    start.Environment["ConnectionStrings__CentralDatabase"] = centralDatabase;
    start.Environment["ConnectionStrings__BranchDatabase"] = branchDatabase;
    start.Environment["CentralConnection__BaseAddress"] = CentralUrl;
    if (url is not null)
        start.Environment["ASPNETCORE_URLS"] = url;
    return start;
}

string Folder(string project) => Path.Combine(root, "src", project);
string Program(string project) => Path.Combine(Folder(project), "bin", "Debug", "net10.0", project.Split('/')[1] + ".dll");

static string FindRepository()
{
    for (var folder = new DirectoryInfo(Environment.CurrentDirectory); folder is not null; folder = folder.Parent)
        if (File.Exists(Path.Combine(folder.FullName, "SupermarketSystem.sln")))
            return folder.FullName;
    throw new DevDataException("Run this inside the repository.");
}

static async Task WaitUntilAsync(string what, Func<Task<bool>> isTrue)
{
    Say($"Waiting until {what}");
    for (var limit = DateTime.UtcNow.AddMinutes(4); DateTime.UtcNow < limit; await Task.Delay(TimeSpan.FromSeconds(3)))
        if (await isTrue())
            return;
    throw new DevDataException($"Gave up waiting until {what}.");
}

static void Say(string text) => Console.WriteLine($"- {text}...");

static string AskForPassword(string label)
{
    Console.Write($"{label}: ");
    if (Console.IsInputRedirected)
        return Console.ReadLine() ?? string.Empty;
    var password = new StringBuilder();
    for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
        if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
        else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
    Console.WriteLine();
    return password.ToString();
}

/// <summary>What can go wrong in a way that the developer can correct.</summary>
internal sealed class DevDataException(string message) : Exception(message);

/// <summary>One product of the sample data. The stock is in the base unit.</summary>
internal sealed record SampleProduct(
    string Sku, string Arabic, string English, string Category, decimal Price, decimal Cost, decimal Stock, int? PackSize = null, bool IsWeighed = false)
{
    public Guid Id { get; set; }
    public Guid UnitId { get; set; }
    public Guid? PackId { get; set; }
    public bool Expires => Category is "DAIRY" or "DRINKS";
}

/// <summary>Calls one of the two programs as one signed-in user. It keeps the cookies itself, because they are marked as https only.</summary>
internal sealed class Api(string address)
{
    private readonly HttpClient _http = new(new HttpClientHandler { UseCookies = false }) { BaseAddress = new Uri($"{address}/api/") };
    private readonly Dictionary<string, string> _cookies = [];

    public async Task SignInAsync(string userName, string password)
    {
        if (!await TrySignInAsync(userName, password))
            throw new DevDataException($"'{userName}' could not sign in.");
    }

    public async Task<bool> TrySignInAsync(string userName, string password)
        => (await SendAsync(HttpMethod.Post, "EmployeeSessions", new { userName, password })).IsSuccessStatusCode;

    public Task ActivateDeviceAsync(string activationCode) => PostAsync("Devices/activate", new { activationCode });

    public async Task<Guid> CreateAsync(string path, object body) => (await PostAsync(path, body))!["id"]!.GetValue<Guid>();
    public Task<JsonNode?> PostAsync(string path, object body) => SendAndReadAsync(HttpMethod.Post, path, body);
    public Task<JsonNode?> PutAsync(string path, object body) => SendAndReadAsync(HttpMethod.Put, path, body);
    public Task<JsonNode?> GetAsync(string path) => SendAndReadAsync(HttpMethod.Get, path, body: null);

    public async Task<List<JsonNode>> GetAllAsync(string path)
    {
        var items = new List<JsonNode>();
        for (var page = 1; ; page++)
        {
            var answer = await GetAsync($"{path}?pageNumber={page}&pageSize=100");
            items.AddRange(answer!["items"]!.AsArray().Select(x => x!));
            if (items.Count >= answer["totalCount"]!.GetValue<int>())
                return items;
        }
    }

    private async Task<JsonNode?> SendAndReadAsync(HttpMethod method, string path, object? body)
    {
        using var response = await SendAsync(method, path, body);
        var text = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
            throw new DevDataException($"{method} {path} failed with {(int)response.StatusCode}: {text}");
        return text.Length == 0 ? null : JsonNode.Parse(text)!["data"];
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
            if (_cookies.Count > 0)
                request.Headers.Add("Cookie", string.Join("; ", _cookies.Select(x => $"{x.Key}={x.Value}")));
            request.Headers.Add("Accept-Language", "en");
            try
            {
                var response = await _http.SendAsync(request);
                // Five sign-ins in a minute are allowed, also for this program.
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < 4)
                {
                    await Task.Delay(TimeSpan.FromSeconds(61));
                    continue;
                }
                KeepCookies(response);
                return response;
            }
            catch (HttpRequestException) when (attempt < 60)
            {
                // The program is still starting.
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
    }

    private void KeepCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return;
        foreach (var pair in values.Select(x => x.Split(';')[0].Split('=', 2)))
            _cookies[pair[0]] = pair[1];
    }
}
