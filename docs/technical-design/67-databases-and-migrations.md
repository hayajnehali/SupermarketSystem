# TD-67 — Databases, Migrations and Sample Data

**Status:** Owner-approved decisions (2027-01-01); implemented for development computers
**Depends on:** TD-02, TD-54, TD-55 and TD-61
**Scope:** The first database of Central and of a branch, how they are updated, the sample data for development, and searching Arabic names.

## Owner decisions

1. **Only what is built.** A table exists only when the program uses it. Every stage of the execution plan adds its own tables.
2. **Arabic search** finds a name without regard to hamza, ta marbuta, alef maqsura, vowel marks and the shape of digits.
3. **Updating** a database is an explicit command after a backup, never automatic. A program refuses to start with an older or a newer database.
4. **Sample data** comes from a command that works only on a development computer. The developer types the password.
5. **SQL Server 2025 Express** for a branch. The edition for Central is decided together with its hosting.
6. **dotnet-ef 10.0.16** as a tool of this repository.

## The databases

| | Central | Branch |
|---|---|---|
| Tables, without the history of migrations | 45 | 35 |
| First migration | `CreateCentralDatabase` | `CreateBranchDatabase` |

- The migrations are in `Persistence/Migrations` of each Infrastructure project.
- No relationship deletes rows by itself (TD-55).
- `FeaturesWithoutServices` in both DbContexts lists what is left out: product attributes, images and availability in Central; purchase, expense and stock-increase requests, discounts, components and print records of an invoice in the branch. A stage removes the lines of its feature and adds a migration.
- A migration that is merged never changes. A correction is a new migration.

## Commands

Run them in the folder of the program, with its settings:

| Command | Purpose |
|---|---|
| `Central.Api update-database`, `Branch.Api update-database` | Creates the database or brings it to the version of the program. Repeating it changes nothing |
| `Central.Api setup` | Makes the first administrator, once |
| `Central.Api sync-permissions` | Adds the permissions of a new version |

To add a migration, for example for the branch:

```powershell
dotnet tool restore
dotnet ef migrations add AddSomething --project src/Branch/Branch.Infrastructure --startup-project src/Branch/Branch.Infrastructure --output-dir Persistence/Migrations
```

- Central.Api, Branch.Api and Branch.Worker compare the versions when they start. With another version they end with a message that says what to do.
- While SQL Server cannot be reached, they wait and write a warning every few seconds. After a power cut SQL Server can need longer to start than the programs.
- The account of `update-database` may change tables. The account of the running program should not. Separate accounts belong to the installation stage.

## Sample data

`dotnet run eng/DevData/dev-data.cs` builds the solution, creates both databases, and enters everything through the real programs and their API. So the data follows every rule, and no sample data is part of the product.

- It accepts only a LocalDB database of the same computer.
- The branch key goes to the user secrets of the computer. No password or key is written to a file of the project.
- Details: [README](../../eng/DevData/README.md).

## Searching names

| Typed | Found |
|---|---|
| ارز | أرز |
| قهوه | قهوة |
| احمد | أحمد |
| 1 لتر | ١ لتر |

- No collation of SQL Server does this; the Arabic ones were tested too.
- `NameSearch` in Infrastructure.Shared simplifies both texts inside the query. All searches of names in Central and the branch use it. The stored name does not change.
- The first idea was an extra column with the simplified name. Measuring showed that it is not needed: one search in 30,000 products takes about 0.15 seconds.
- Searches by a number only, for example an invoice number, compare as before.

## The rare slow read (BRC-30)

One search took 25 seconds during these checks, and less than 0.2 seconds when it was repeated. SQL Server had recorded the reason: the query waited for memory (`RESOURCE_SEMAPHORE`, longest wait 25,006 ms).

- A query that sorts reserves memory first, for the longest possible names. The search in 30,000 products asked for 79 MB and used almost nothing. The development computer had little free memory, so SQL Server made the query wait for 25 seconds and then ran it with less.
- **Correction:** `BranchProducts` has an index on the SKU, which is the order of its lists. The same search then asks for no memory and takes about 0.1 seconds.
- While the checks of all stages ran, SQL Server was watched. No other query of the branch asked for more than 4 MB. In Central the list of selling prices asked for 8 MB.
- The two cases of BRC-30 were another query, reading a list of 1,000 prices, and ended with a timeout of 30 seconds. The same wait explains them, but it was not seen happening there. **BRC-30 therefore stays open** until the checks ran on the real branch computer with enough memory.

## dotnet-ef

Version 10.0.16, published by Microsoft, MIT license according to its package metadata, no cost. Commercial use is allowed, and redistribution must include the notice. It runs on development computers only and is not part of the product. Evidence: [package](https://www.nuget.org/packages/dotnet-ef/10.0.16).

## Known limits

- No real server was touched. Installing, backing up and restoring belong to stage 12 of the [execution plan](../roadmaps/PROJECT-EXECUTION-PLAN.md).
- The development computer runs SQL Server 2019 as LocalDB. The checks must run on SQL Server 2025 before the first branch.
- A search for a part of a name reads all products. This is fast enough for the measured size.
