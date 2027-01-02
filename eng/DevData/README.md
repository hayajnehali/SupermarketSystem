# Sample data for a development computer

```powershell
dotnet run eng/DevData/dev-data.cs
```

It asks for one password (12 characters or more) and uses it for all sample users. It takes about two minutes.

| User | Role |
|---|---|
| `admin` | Central administrator |
| `pricing` | Pricing clerk |
| `manager` | Branch manager, BR01 |
| `clerk` | Inventory clerk, BR01 |
| `cashier` | Cashier, BR01 |

It makes two branches, twelve products with prices and barcodes, stock in two locations, an approved purchase order that waits to be received, three sales, and one cash difference that waits for a review.

| Command | Purpose |
|---|---|
| `dotnet run eng/DevData/dev-data.cs reset` | Deletes both databases after a confirmation and starts again |
| `dotnet run eng/DevData/dev-data.cs device-code` | Gives an activation code for the free register `POS-02` |

- Only the LocalDB databases in `appsettings.Development.json` are accepted, so it cannot reach a real server.
- Ports 5101 and 5102 must be free.
- The branch key is stored in the user secrets of this computer, where Branch.Api and Branch.Worker read it.
