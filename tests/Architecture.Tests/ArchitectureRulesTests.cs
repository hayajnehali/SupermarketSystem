using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// اختبارات معمارية تفحص مراجع المشاريع واتجاه الاعتماديات وحدود الطبقات، وتمنع إدخال أنماط أو تبعيات تخالف قرارات هندسة المشروع.
/// </summary>
public sealed class ArchitectureRulesTests
{
    private static readonly string Root = FindRepositoryRoot();

    [Fact]
    public void Domain_projects_must_reference_only_approved_shared_projects()
    {
        AssertProjectReferences(
            "src/Central/Central.Domain/Central.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Shared/Supermarket.Domain.Shared/Supermarket.Domain.Shared.csproj");
        AssertProjectReferences(
            "src/Branch/Branch.Domain/Branch.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Shared/Supermarket.Domain.Shared/Supermarket.Domain.Shared.csproj");
    }

    [Fact]
    public void Shared_domain_project_must_be_dependency_free()
    {
        var sharedProjectPath = FullPath("src/Shared/Supermarket.Domain.Shared/Supermarket.Domain.Shared.csproj");
        var sharedProject = XDocument.Load(sharedProjectPath);

        Assert.Empty(sharedProject.Descendants()
            .Where(element => element.Name.LocalName is "ProjectReference" or "PackageReference"));

        var sourceDirectory = Path.GetDirectoryName(sharedProjectPath)!;
        foreach (var sourceFile in Directory.EnumerateFiles(sourceDirectory, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            Assert.False(source.Contains("Central.", StringComparison.Ordinal)
                         || source.Contains("Branch.", StringComparison.Ordinal)
                         || source.Contains("Microsoft.EntityFrameworkCore", StringComparison.Ordinal),
                $"Shared Domain kernel contains a host-specific or persistence dependency: {Path.GetRelativePath(Root, sourceFile)}");
        }
    }

    [Fact]
    public void Central_and_Branch_must_reuse_the_shared_domain_identity_bases()
    {
        var sharedDirectory = FullPath("src/Shared/Supermarket.Domain.Shared");
        var centralDirectory = FullPath("src/Central/Central.Domain");
        var branchDirectory = FullPath("src/Branch/Branch.Domain");

        Assert.Single(Directory.EnumerateFiles(sharedDirectory, "EntityBase.cs", SearchOption.AllDirectories));
        Assert.Single(Directory.EnumerateFiles(sharedDirectory, "AggregateRoot.cs", SearchOption.AllDirectories));

        foreach (var domainDirectory in new[] { centralDirectory, branchDirectory })
        {
            var sourceFiles = Directory.EnumerateFiles(domainDirectory, "*.cs", SearchOption.AllDirectories);
            foreach (var sourceFile in sourceFiles)
            {
                var source = File.ReadAllText(sourceFile);
                Assert.DoesNotContain("class EntityBase", source);
                Assert.DoesNotContain("class AggregateRoot", source);
            }
        }
    }

    [Fact]
    public void Application_projects_must_depend_only_on_inward_contracts()
    {
        AssertProjectReferences(
            "src/Central/Central.Application/Central.Application.csproj",
            "src/Central/Central.Domain/Central.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
        AssertProjectReferences(
            "src/Branch/Branch.Application/Branch.Application.csproj",
            "src/Branch/Branch.Domain/Branch.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
    }

    [Fact]
    public void Infrastructure_projects_may_implement_application_and_domain_contracts()
    {
        AssertProjectReferences(
            "src/Central/Central.Infrastructure/Central.Infrastructure.csproj",
            "src/Central/Central.Application/Central.Application.csproj",
            "src/Central/Central.Domain/Central.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
        AssertProjectReferences(
            "src/Branch/Branch.Infrastructure/Branch.Infrastructure.csproj",
            "src/Branch/Branch.Application/Branch.Application.csproj",
            "src/Branch/Branch.Domain/Branch.Domain.csproj",
            "src/BuildingBlocks/Supermarket.BuildingBlocks/Supermarket.BuildingBlocks.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
    }

    [Fact]
    public void Hosts_must_be_the_only_outer_composition_layers()
    {
        AssertProjectReferences(
            "src/Central/Central.Api/Central.Api.csproj",
            "src/Central/Central.Application/Central.Application.csproj",
            "src/Central/Central.Infrastructure/Central.Infrastructure.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
        AssertProjectReferences(
            "src/Central/Central.Worker/Central.Worker.csproj",
            "src/Central/Central.Application/Central.Application.csproj",
            "src/Central/Central.Infrastructure/Central.Infrastructure.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
        AssertProjectReferences(
            "src/Branch/Branch.Api/Branch.Api.csproj",
            "src/Branch/Branch.Application/Branch.Application.csproj",
            "src/Branch/Branch.Infrastructure/Branch.Infrastructure.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
        AssertProjectReferences(
            "src/Branch/Branch.Worker/Branch.Worker.csproj",
            "src/Branch/Branch.Application/Branch.Application.csproj",
            "src/Branch/Branch.Infrastructure/Branch.Infrastructure.csproj",
            "src/Contracts/Supermarket.Contracts/Supermarket.Contracts.csproj");
    }

    [Fact]
    public void Domain_and_application_must_not_reference_entity_framework_core()
    {
        var protectedProjects = new[]
        {
            "src/Central/Central.Domain/Central.Domain.csproj",
            "src/Central/Central.Application/Central.Application.csproj",
            "src/Branch/Branch.Domain/Branch.Domain.csproj",
            "src/Branch/Branch.Application/Branch.Application.csproj"
        };

        foreach (var relativePath in protectedProjects)
        {
            var project = XDocument.Load(FullPath(relativePath));
            var packageReferences = project.Descendants()
                .Where(element => element.Name.LocalName == "PackageReference")
                .Select(element => (string?)element.Attribute("Include") ?? string.Empty);

            Assert.DoesNotContain(packageReferences, package =>
                package.Contains("EntityFrameworkCore", StringComparison.OrdinalIgnoreCase));

            var sourceDirectory = Path.GetDirectoryName(FullPath(relativePath))!;
            foreach (var sourceFile in Directory.EnumerateFiles(sourceDirectory, "*.cs", SearchOption.AllDirectories))
            {
                var source = File.ReadAllText(sourceFile);
                Assert.False(source.Contains("Microsoft.EntityFrameworkCore", StringComparison.Ordinal),
                    $"EF Core namespace found in protected layer: {Path.GetRelativePath(Root, sourceFile)}");
            }
        }
    }

    [Fact]
    public void Repositories_must_never_commit_the_unit_of_work()
    {
        var repositoryDirectories = Directory.EnumerateDirectories(
            FullPath("src"), "Repositories", SearchOption.AllDirectories);

        foreach (var directory in repositoryDirectories)
        foreach (var sourceFile in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            Assert.False(Regex.IsMatch(source, @"\bSaveChanges(?:Async)?\s*\("),
                $"Repository commits persistence directly: {Path.GetRelativePath(Root, sourceFile)}");
        }
    }

    [Fact]
    public void Product_unit_must_not_have_a_standalone_repository()
    {
        var forbiddenNames = new[]
        {
            "ProductUnitRepository.cs",
            "IProductUnitRepository.cs"
        };

        var sourceFiles = Directory.EnumerateFiles(FullPath("src"), "*.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var forbiddenName in forbiddenNames)
            Assert.DoesNotContain(forbiddenName, sourceFiles);
    }

    [Fact]
    public void MediatR_must_not_be_added_without_architecture_approval()
    {
        var projectFiles = Directory.EnumerateFiles(FullPath("src"), "*.csproj", SearchOption.AllDirectories);
        foreach (var projectFile in projectFiles)
        {
            var project = File.ReadAllText(projectFile);
            Assert.False(project.Contains("MediatR", StringComparison.OrdinalIgnoreCase),
                $"MediatR package/reference found in {Path.GetRelativePath(Root, projectFile)}");
        }

        foreach (var sourceFile in Directory.EnumerateFiles(FullPath("src"), "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            Assert.False(source.Contains("using MediatR", StringComparison.Ordinal),
                $"MediatR namespace found in {Path.GetRelativePath(Root, sourceFile)}");
        }
    }


    [Fact]
    public void Specialized_repositories_must_not_depend_on_a_DbContext()
    {
        var repositoryDirectories = Directory.EnumerateDirectories(
            FullPath("src"), "Repositories", SearchOption.AllDirectories);

        foreach (var directory in repositoryDirectories)
        foreach (var sourceFile in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(sourceFile).Equals("BaseRepository.cs", StringComparison.Ordinal))
                continue;

            var source = File.ReadAllText(sourceFile);
            Assert.False(source.Contains("DbContext", StringComparison.Ordinal),
                $"Specialized repository depends directly on a DbContext: {Path.GetRelativePath(Root, sourceFile)}");
        }
    }

    [Fact]
    public void IQueryable_and_EF_Core_must_not_leak_into_application_projects()
    {
        var applicationDirectories = new[]
        {
            FullPath("src/Central/Central.Application"),
            FullPath("src/Branch/Branch.Application")
        };

        foreach (var directory in applicationDirectories)
        foreach (var sourceFile in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            Assert.False(Regex.IsMatch(source, @"\bIQueryable\s*<"),
                $"IQueryable leaked into Application: {Path.GetRelativePath(Root, sourceFile)}");
            Assert.False(source.Contains("Microsoft.EntityFrameworkCore", StringComparison.Ordinal),
                $"EF Core leaked into Application: {Path.GetRelativePath(Root, sourceFile)}");
            Assert.False(source.Contains("Central.Infrastructure", StringComparison.Ordinal)
                         || source.Contains("Branch.Infrastructure", StringComparison.Ordinal),
                $"Infrastructure dependency leaked into Application: {Path.GetRelativePath(Root, sourceFile)}");
        }
    }

    [Fact]
    public void Generic_base_repositories_must_be_constrained_to_aggregate_roots()
    {
        var baseRepositories = Directory.EnumerateFiles(
            FullPath("src"), "BaseRepository.cs", SearchOption.AllDirectories);

        foreach (var sourceFile in baseRepositories)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.Contains("where TEntity : AggregateRoot", source);
            Assert.Contains("IBaseRepository<TEntity>", source);
        }
    }

    [Fact]
    public void Base_repository_must_not_commit_changes()
    {
        var baseRepositories = Directory.EnumerateFiles(
            FullPath("src"), "BaseRepository.cs", SearchOption.AllDirectories);

        foreach (var sourceFile in baseRepositories)
        {
            var source = File.ReadAllText(sourceFile);
            Assert.False(Regex.IsMatch(source, @"\bSaveChanges(?:Async)?\s*\("),
                $"Base repository commits persistence directly: {Path.GetRelativePath(Root, sourceFile)}");
        }
    }

    [Fact]
    public void Every_class_must_have_an_Arabic_xml_summary()
    {
        var sourceRoots = new[]
        {
            FullPath("src"),
            FullPath("tests")
        };

        foreach (var sourceRoot in sourceRoots)
        foreach (var sourceFile in Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            var classDeclarations = Regex.Matches(
                source,
                @"(?m)^[ \t]*(?:(?:public|internal|private|protected)\s+)?(?:(?:abstract|sealed|static|partial|new)\s+)*class\s+\w+");

            foreach (Match declaration in classDeclarations)
            {
                var precedingSource = source[..declaration.Index];
                const string summaryEndTag = "/// </summary>";
                const string summaryStartTag = "/// <summary>";

                var summaryEnd = precedingSource.LastIndexOf(summaryEndTag, StringComparison.Ordinal);
                Assert.True(
                    summaryEnd >= 0,
                    $"Class is missing an XML summary: {Path.GetRelativePath(Root, sourceFile)}");

                var afterSummary = precedingSource[(summaryEnd + summaryEndTag.Length)..];
                Assert.True(
                    string.IsNullOrWhiteSpace(afterSummary),
                    $"Class XML summary must appear immediately before the declaration: {Path.GetRelativePath(Root, sourceFile)}");

                var summaryStart = precedingSource.LastIndexOf(summaryStartTag, summaryEnd, StringComparison.Ordinal);
                Assert.True(
                    summaryStart >= 0,
                    $"Class is missing an XML summary opening tag: {Path.GetRelativePath(Root, sourceFile)}");

                var summary = precedingSource[summaryStart..summaryEnd];
                Assert.Matches(new Regex("[\u0600-\u06FF]"), summary);
            }
        }
    }

    [Fact]
    public void EF_Core_configurations_must_not_introduce_new_explicit_table_or_column_name_literals()
    {
        var baselinePath = FullPath("tests/Architecture.Tests/ef-core-explicit-name-mappings.baseline");
        var baseline = File.ReadLines(baselinePath)
            .Where(line => !string.IsNullOrWhiteSpace(line) && !line.StartsWith("#", StringComparison.Ordinal))
            .Select(line => line.Split('|', 3))
            .GroupBy(fields => fields[0], StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group
                    .GroupBy(fields => $"{fields[1]}|{fields[2]}", StringComparer.Ordinal)
                    .ToDictionary(mapping => mapping.Key, mapping => mapping.Count(), StringComparer.Ordinal),
                StringComparer.Ordinal);

        var explicitNamePattern = new Regex(
            @"\.\s*(?<method>ToTable|HasColumnName)\s*\(\s*(?:\$@|@\$|@|\$)?""(?<name>(?:\\.|[^""\\])*)""",
            RegexOptions.CultureInvariant);

        var infrastructureRoots = new[]
        {
            FullPath("src/Central/Central.Infrastructure"),
            FullPath("src/Branch/Branch.Infrastructure")
        };

        foreach (var infrastructureRoot in infrastructureRoots)
        foreach (var sourceFile in Directory.EnumerateFiles(infrastructureRoot, "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(sourceFile);
            if (!source.Contains("IEntityTypeConfiguration<", StringComparison.Ordinal))
                continue;

            var relativePath = Path.GetRelativePath(Root, sourceFile).Replace('\\', '/');
            var approvedMappings = baseline.GetValueOrDefault(relativePath)
                ?? new Dictionary<string, int>(StringComparer.Ordinal);
            var currentMappings = explicitNamePattern.Matches(source)
                .Cast<Match>()
                .GroupBy(
                    match => $"{match.Groups["method"].Value}|{match.Groups["name"].Value}",
                    StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

            foreach (var (mapping, currentCount) in currentMappings)
            {
                var approvedCount = approvedMappings.GetValueOrDefault(mapping);
                Assert.True(
                    currentCount <= approvedCount,
                    $"EF Core configuration introduced an unapproved {mapping} string-literal mapping in {relativePath}. Use conventions or obtain explicit owner approval and document the physical-schema reason before updating the baseline.");
            }
        }
    }

    [Fact]
    public void Persisted_domain_enum_values_must_match_the_TD35_registry()
    {
        var matrixPath = FullPath("docs/technical-design/35-domain-physical-code-parity-matrix.md");
        var expectedByEnum = new Dictionary<string, Dictionary<string, byte>>(StringComparer.Ordinal);

        foreach (var line in File.ReadLines(matrixPath))
        {
            if (!line.StartsWith("|", StringComparison.Ordinal))
                continue;

            var cells = line.Split('|').Skip(1).Take(6).Select(cell => cell.Trim()).ToArray();
            if (cells.Length < 4)
                continue;

            var enumNameMatch = Regex.Match(cells[0], @"`(?<name>[A-Za-z_][A-Za-z0-9_]*)`");
            var sourcePathMatch = Regex.Match(cells[1], @"`(?<path>src/[^\`]+)`");
            if (!enumNameMatch.Success || !sourcePathMatch.Success)
                continue;

            var enumName = enumNameMatch.Groups["name"].Value;
            var sourcePath = sourcePathMatch.Groups["path"].Value;
            Assert.True(File.Exists(FullPath(sourcePath)), $"TD-35 source file does not exist: {sourcePath}");

            var expectedValuesText = cells[3];
            if (expectedValuesText.StartsWith("Branch subset:", StringComparison.Ordinal))
                expectedValuesText = expectedValuesText["Branch subset:".Length..].Split('.')[0];

            var assignments = Regex.Matches(
                expectedValuesText,
                @"(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*=\s*(?<value>\d+)");
            Assert.NotEmpty(assignments);

            var expectedValues = assignments.ToDictionary(
                match => match.Groups["name"].Value,
                match => byte.Parse(match.Groups["value"].Value, System.Globalization.CultureInfo.InvariantCulture),
                StringComparer.Ordinal);
            expectedByEnum.Add(enumName, expectedValues);
        }

        Assert.Equal(19, expectedByEnum.Count);

        var centralAssembly = typeof(Central.Domain.ProductCatalog.ProductStatus).Assembly;
        var branchAssembly = typeof(Branch.Domain.Inventory.Stock.InventoryBatchStatus).Assembly;

        foreach (var (enumName, expectedValues) in expectedByEnum)
        {
            var sourcePath = enumName switch
            {
                "ProductStatus" or "ProductUnitKind" => "Central",
                _ => "Branch"
            };
            var assembly = sourcePath == "Central" ? centralAssembly : branchAssembly;
            var enumType = Assert.Single(assembly.GetTypes().Where(type => type.IsEnum && type.Name == enumName));

            Assert.Equal(typeof(byte), Enum.GetUnderlyingType(enumType));

            var actualValues = Enum.GetNames(enumType).ToDictionary(
                name => name,
                name => Convert.ToByte(Enum.Parse(enumType, name), System.Globalization.CultureInfo.InvariantCulture),
                StringComparer.Ordinal);

            Assert.Equal(actualValues.Count, actualValues.Values.Distinct().Count());
            Assert.Equal(
                expectedValues.OrderBy(pair => pair.Key, StringComparer.Ordinal),
                actualValues.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        }
    }

    [Fact]
    public void All_inventory_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "inventory",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/18-inventory-stock-detailed-schema.md",
                "docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md"
            },
            expectedTableCount: 36);
    }

    [Fact]
    public void Operations_tables_must_have_physical_column_definitions_except_the_approved_payroll_placeholder()
    {
        AssertPhysicalTableColumnCoverage(
            "operations",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
                "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
            },
            expectedTableCount: 7,
            excludedTables: new[] { "operations.PayrollTrackingRecords" });
    }

    [Fact]
    public void Maintenance_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "maintenance",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
                "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
            },
            expectedTableCount: 6);
    }

    [Fact]
    public void Alert_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "alerts",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
                "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
            },
            expectedTableCount: 6);
    }

    [Fact]
    public void Audit_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "audit",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
                "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
            },
            expectedTableCount: 4);
    }

    [Fact]
    public void Reporting_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "reporting",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
                "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
            },
            expectedTableCount: 1);
    }

    [Fact]
    public void Payroll_tracking_must_remain_an_unmapped_scope_placeholder_until_owner_approval()
    {
        var logicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md"));
        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"));

        Assert.Contains("operations.PayrollTrackingRecords", logicalSchema);
        Assert.Contains("Before columns or supporting tables are designed, the project owner must approve the precise payroll-tracking scope.", logicalSchema);
        Assert.Contains("reporting/tracking placeholder only", physicalSchema);
        Assert.Contains("no salary computation, payslip, attendance-to-payroll calculation or salary payment workflow is authorized", physicalSchema);

        var lines = logicalSchema.Split('\n');
        var headingIndex = Array.FindIndex(
            lines,
            line => line.Contains("operations.PayrollTrackingRecords", StringComparison.Ordinal)
                && line.StartsWith("### ", StringComparison.Ordinal));
        Assert.True(headingIndex >= 0, "Payroll tracking placeholder heading is missing.");

        var endIndex = headingIndex + 1;
        while (endIndex < lines.Length && !lines[endIndex].StartsWith("### ", StringComparison.Ordinal)
            && !lines[endIndex].StartsWith("## ", StringComparison.Ordinal))
            endIndex++;

        var section = string.Join(Environment.NewLine, lines[headingIndex..endIndex]);
        Assert.DoesNotContain("| Column | SQL Server type | Null | Rule |", section, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void All_physically_defined_inventory_tables_must_have_physical_column_definitions()
    {
        var inventoryPath = "docs/technical-design/13-complete-database-table-inventory.md";

        AssertPhysicalTableColumnCoverage("auth", inventoryPath, new[]
        {
            "docs/technical-design/15-organization-access-detailed-schema.md",
            "docs/technical-design/32a-central-identity-organization-physical-schema.md"
        }, expectedTableCount: 4);

        AssertPhysicalTableColumnCoverage("org", inventoryPath, new[]
        {
            "docs/technical-design/15-organization-access-detailed-schema.md",
            "docs/technical-design/32a-central-identity-organization-physical-schema.md",
            "docs/technical-design/32d-branch-access-offline-physical-schema.md"
        }, expectedTableCount: 16);

        AssertPhysicalTableColumnCoverage("sync", inventoryPath, new[]
        {
            "docs/technical-design/12-sql-server-durable-messaging-schema.md"
        }, expectedTableCount: 5);

        AssertPhysicalTableColumnCoverage("procurement", inventoryPath, new[]
        {
            "docs/technical-design/17-procurement-detailed-schema.md",
            "docs/technical-design/32c-central-procurement-physical-schema.md"
        }, expectedTableCount: 28);

        AssertPhysicalTableColumnCoverage("catalog", inventoryPath, new[]
        {
            "docs/technical-design/16-product-catalog-detailed-schema.md",
            "docs/technical-design/32b-central-product-catalog-physical-schema.md",
            "docs/technical-design/32k-bilingual-product-catalog-physical-schema.md"
        }, expectedTableCount: 15);

        AssertPhysicalTableColumnCoverage("inventory", inventoryPath, new[]
        {
            "docs/technical-design/18-inventory-stock-detailed-schema.md",
            "docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md"
        }, expectedTableCount: 36);

        AssertPhysicalTableColumnCoverage("pricing", inventoryPath, new[]
        {
            "docs/technical-design/19-pricing-promotions-detailed-schema.md",
            "docs/technical-design/32f-central-pricing-promotions-physical-schema.md"
        }, expectedTableCount: 12);

        AssertPhysicalTableColumnCoverage("sales", inventoryPath, new[]
        {
            "docs/technical-design/20-pos-sales-returns-detailed-schema.md",
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md"
        }, expectedTableCount: 24);

        AssertPhysicalTableColumnCoverage("payments", inventoryPath, new[]
        {
            "docs/technical-design/21-payments-refunds-detailed-schema.md",
            "docs/technical-design/32h-payments-refunds-physical-schema.md"
        }, expectedTableCount: 15, excludedTables: new[] { "payments.RefundAttempts" });

        AssertPhysicalTableColumnCoverage("online", inventoryPath, new[]
        {
            "docs/technical-design/22-online-crm-fulfillment-detailed-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md"
        }, expectedTableCount: 17);

        AssertPhysicalTableColumnCoverage("fulfillment", inventoryPath, new[]
        {
            "docs/technical-design/22-online-crm-fulfillment-detailed-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md"
        }, expectedTableCount: 19);

        AssertPhysicalTableColumnCoverage("crm", inventoryPath, new[]
        {
            "docs/technical-design/22-online-crm-fulfillment-detailed-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md"
        }, expectedTableCount: 11);

        AssertPhysicalTableColumnCoverage("operations", inventoryPath, new[]
        {
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
        }, expectedTableCount: 7, excludedTables: new[] { "operations.PayrollTrackingRecords" });

        AssertPhysicalTableColumnCoverage("maintenance", inventoryPath, new[]
        {
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
        }, expectedTableCount: 6);

        AssertPhysicalTableColumnCoverage("alerts", inventoryPath, new[]
        {
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
        }, expectedTableCount: 6);

        AssertPhysicalTableColumnCoverage("audit", inventoryPath, new[]
        {
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
        }, expectedTableCount: 4);

        AssertPhysicalTableColumnCoverage("reporting", inventoryPath, new[]
        {
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md"
        }, expectedTableCount: 1);
    }

    [Fact]
    public void All_catalog_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "catalog",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/16-product-catalog-detailed-schema.md",
                "docs/technical-design/32b-central-product-catalog-physical-schema.md",
                "docs/technical-design/32k-bilingual-product-catalog-physical-schema.md"
            },
            expectedTableCount: 15);
    }

    [Fact]
    public void All_pricing_tables_must_have_physical_column_definitions()
    {
        AssertPhysicalTableColumnCoverage(
            "pricing",
            "docs/technical-design/13-complete-database-table-inventory.md",
            new[]
            {
                "docs/technical-design/19-pricing-promotions-detailed-schema.md",
                "docs/technical-design/32f-central-pricing-promotions-physical-schema.md"
            },
            expectedTableCount: 12);
    }

    [Fact]
    public void Inventory_batch_provenance_must_preserve_branch_and_central_projection_boundaries()
    {
        var branchSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32e-branch-inventory-physical-schema.md"));
        var centralSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32l-central-inventory-physical-schema.md"));
        var logicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/18-inventory-stock-detailed-schema.md"));

        Assert.Contains(
            "composite FK `(SourcePurchaseReceiptLineId, ProductId, ProductUnitId)` to the receipt-line alternate key `(PurchaseReceiptLineId, ProductId, ProductUnitId)`",
            branchSchema);
        Assert.Contains("filtered unique index on non-null `SourcePurchaseReceiptLineId`", branchSchema);
        Assert.Contains("Central synchronized receipt projections retain the source GUID only as correlation data", branchSchema);

        Assert.Contains("Unique (SourceBranchId, SourceRecordId)", centralSchema);
        Assert.Contains("Local composite FK → procurement.PurchaseReceiptLines (PurchaseReceiptLineId, ProductId, ProductUnitId)", centralSchema);
        Assert.Contains(
            "filtered unique UX_InventoryBatches_SourceBranch_SourcePurchaseReceiptLine on (SourceBranchId, SourcePurchaseReceiptLineId) WHERE SourcePurchaseReceiptLineId IS NOT NULL",
            centralSchema);
        Assert.Contains("Central generates a local `CentralInventoryBatchId` Guid PK", centralSchema);

        Assert.Contains("SourceStockTransferLineId` is non-unique", logicalSchema);
        Assert.Contains("filtered unique index on `SourceStockTransferReceiptLineId` WHERE it IS NOT NULL", logicalSchema);
        Assert.Contains("SourceStocktakeVarianceDecisionAllocationId` is nullable", logicalSchema);
    }

    [Fact]
    public void TD13_crosswalk_must_distinguish_226_physical_tables_from_two_nonphysical_entries()
    {
        // This is an inventory/classification guard, not a field-level physical-schema approval.
        var crosswalkPath = FullPath(
            "docs/technical-design/reviews/2026-12-13-phase-7-td13-table-source-crosswalk-matrix.md");
        var rows = File.ReadAllLines(crosswalkPath)
            .Where(line => line.StartsWith("| `", StringComparison.Ordinal))
            .Select(line => line.Split('|')
                .Skip(1)
                .Take(6)
                .Select(cell => cell.Trim())
                .ToArray())
            .ToArray();

        Assert.Equal(228, rows.Length);
        Assert.Equal(228, rows.Select(row => row[0]).Distinct(StringComparer.Ordinal).Count());

        var physicalRows = rows
            .Where(row => row[5] == "Physical table — row-level final approval pending")
            .ToArray();
        Assert.Equal(226, physicalRows.Length);

        var deferredPlaceholder = Assert.Single(rows.Where(row =>
            row[0] == "`operations.PayrollTrackingRecords`" &&
            row[5] == "Deferred non-physical placeholder — no table definition"));
        Assert.Equal("TD50", deferredPlaceholder[4]);

        var excludedProposal = Assert.Single(rows.Where(row =>
            row[0] == "`payments.RefundAttempts`" &&
            row[5] == "Excluded first-release proposal — do not create without new decision"));
        Assert.Equal("TD47", excludedProposal[4]);

        var expectedBatchCounts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["TD41"] = 20,
            ["TD42"] = 15,
            ["TD43"] = 28,
            ["TD44"] = 36,
            ["TD45"] = 12,
            ["TD46"] = 24,
            ["TD47"] = 15,
            ["TD48"] = 36,
            ["TD49"] = 11,
            ["TD50"] = 24,
            ["TD51"] = 5
        };

        var actualBatchCounts = physicalRows
            .GroupBy(row => row[4], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        Assert.Equal(expectedBatchCounts.Count, actualBatchCounts.Count);
        foreach (var (batch, expectedCount) in expectedBatchCounts)
        {
            Assert.Equal(expectedCount, actualBatchCounts[batch]);
        }

        Assert.All(physicalRows, row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row[0]));
            Assert.False(string.IsNullOrWhiteSpace(row[3]));
            Assert.False(string.IsNullOrWhiteSpace(row[4]));
        });
    }

    [Fact]
    public void Every_inventory_table_must_have_a_detailed_physical_schema_heading()
    {
        var inventoryPath = FullPath("docs/technical-design/13-complete-database-table-inventory.md");
        var tableNames = Regex.Matches(
                File.ReadAllText(inventoryPath),
                @"^\|\s*`(?<table>[a-z]+\.[A-Za-z][A-Za-z0-9_]*)`\s*\|",
                RegexOptions.Multiline)
            .Select(match => match.Groups["table"].Value)
            .ToArray();

        Assert.Equal(228, tableNames.Length);

        var physicalDocuments = new[]
        {
            "docs/technical-design/12-sql-server-durable-messaging-schema.md",
            "docs/technical-design/15-organization-access-detailed-schema.md",
            "docs/technical-design/16-product-catalog-detailed-schema.md",
            "docs/technical-design/17-procurement-detailed-schema.md",
            "docs/technical-design/18-inventory-stock-detailed-schema.md",
            "docs/technical-design/19-pricing-promotions-detailed-schema.md",
            "docs/technical-design/20-pos-sales-returns-detailed-schema.md",
            "docs/technical-design/21-payments-refunds-detailed-schema.md",
            "docs/technical-design/22-online-crm-fulfillment-detailed-schema.md",
            "docs/technical-design/23-operations-maintenance-alerts-audit-reporting-schema.md",
            "docs/technical-design/32a-central-identity-organization-physical-schema.md",
            "docs/technical-design/32b-central-product-catalog-physical-schema.md",
            "docs/technical-design/32c-central-procurement-physical-schema.md",
            "docs/technical-design/32d-branch-access-offline-physical-schema.md",
            "docs/technical-design/32e-branch-inventory-physical-schema.md",
            "docs/technical-design/32f-central-pricing-promotions-physical-schema.md",
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md",
            "docs/technical-design/32h-payments-refunds-physical-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md",
            "docs/technical-design/32k-bilingual-product-catalog-physical-schema.md",
            "docs/technical-design/32l-central-inventory-physical-schema.md",
            "docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md"
        };

        var physicalTableHeadings = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relativePath in physicalDocuments)
        {
            var fullPath = FullPath(relativePath);
            Assert.True(File.Exists(fullPath), $"Physical schema document is missing: {relativePath}");

            foreach (var line in File.ReadLines(fullPath))
            {
                if (!Regex.IsMatch(line, @"^#{2,4}\s"))
                    continue;

                string? currentSchema = null;
                foreach (Match match in Regex.Matches(
                             line,
                             @"`(?<name>[A-Za-z][A-Za-z0-9]*(?:\.[A-Za-z][A-Za-z0-9_]*)?)`"))
                {
                    var name = match.Groups["name"].Value;
                    var separatorIndex = name.IndexOf('.');
                    if (separatorIndex >= 0)
                    {
                        currentSchema = name[..separatorIndex];
                        physicalTableHeadings.Add(name);
                    }
                    else if (currentSchema is not null && char.IsUpper(name[0]))
                    {
                        physicalTableHeadings.Add($"{currentSchema}.{name}");
                    }
                }
            }
        }

        var missingTables = tableNames
            .Where(tableName => !physicalTableHeadings.Contains(tableName))
            .OrderBy(tableName => tableName, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            missingTables.Length == 0,
            $"Inventory tables without a detailed physical schema heading: {string.Join(", ", missingTables)}");
    }

    [Fact]
    public void All_inventory_tables_must_be_covered_by_physical_schema_documents()
    {
        var inventoryPath = FullPath("docs/technical-design/13-complete-database-table-inventory.md");
        var tableNames = Regex.Matches(
                File.ReadAllText(inventoryPath),
                @"^\|\s*`(?<table>[a-z]+\.[A-Za-z][A-Za-z0-9_]*)`\s*\|",
                RegexOptions.Multiline)
            .Select(match => match.Groups["table"].Value)
            .ToArray();

        Assert.Equal(228, tableNames.Length);
        Assert.Equal(tableNames.Length, tableNames.Distinct(StringComparer.Ordinal).Count());

        var physicalDocuments = new[]
        {
            "docs/technical-design/12-sql-server-durable-messaging-schema.md",
            "docs/technical-design/32a-central-identity-organization-physical-schema.md",
            "docs/technical-design/32b-central-product-catalog-physical-schema.md",
            "docs/technical-design/32c-central-procurement-physical-schema.md",
            "docs/technical-design/32d-branch-access-offline-physical-schema.md",
            "docs/technical-design/32e-branch-inventory-physical-schema.md",
            "docs/technical-design/32f-central-pricing-promotions-physical-schema.md",
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md",
            "docs/technical-design/32h-payments-refunds-physical-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md",
            "docs/technical-design/32k-bilingual-product-catalog-physical-schema.md",
            "docs/technical-design/32l-central-inventory-physical-schema.md",
            "docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md"
        };

        var physicalText = string.Join(
            Environment.NewLine,
            physicalDocuments.Select(path =>
            {
                var fullPath = FullPath(path);
                Assert.True(File.Exists(fullPath), $"Physical schema document is missing: {path}");
                return File.ReadAllText(fullPath);
            }));

        var missingTables = tableNames
            .Where(tableName =>
            {
                var unqualifiedName = tableName[(tableName.IndexOf('.') + 1)..];
                return !Regex.IsMatch(
                    physicalText,
                    $@"(?<![A-Za-z0-9_]){Regex.Escape(unqualifiedName)}(?![A-Za-z0-9_])");
            })
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(missingTables);
    }


    [Fact]
    public void Physical_check_manifest_source_lines_must_reference_their_named_constraints()
    {
        var manifestPath = FullPath("docs/technical-design/37-physical-check-source-manifest.csv");
        var manifestLines = File.ReadAllLines(manifestPath);

        Assert.True(manifestLines.Length > 1, "The physical CHECK source manifest must contain data rows.");

        var validatedRows = 0;
        foreach (var line in manifestLines.Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            var match = Regex.Match(
                line,
                "^\\\"(?<document>[^\\\"]+)\\\",\\\"(?<path>[^\\\"]+)\\\",\\\"(?<line>\\d+)\\\",\\\"(?<constraint>[^\\\"]+)\\\"");

            Assert.True(match.Success, $"Invalid physical CHECK manifest row: {line}");

            var sourcePath = match.Groups["path"].Value;
            var constraintName = match.Groups["constraint"].Value;
            var sourceLineNumber = int.Parse(
                match.Groups["line"].Value,
                System.Globalization.CultureInfo.InvariantCulture);
            var fullSourcePath = FullPath(sourcePath);

            Assert.True(File.Exists(fullSourcePath), $"Physical CHECK source document is missing: {sourcePath}");

            var sourceLines = File.ReadAllLines(fullSourcePath);
            Assert.InRange(sourceLineNumber, 1, sourceLines.Length);
            Assert.Contains(
                constraintName,
                sourceLines[sourceLineNumber - 1]);

            validatedRows++;
        }

        Assert.True(validatedRows > 0, "No physical CHECK manifest rows were validated.");
    }


    [Fact]
    public void Physical_code_mapping_source_lines_must_reference_their_named_constraints()
    {
        var mappingRows = File.ReadLines(FullPath("docs/technical-design/38-code-family-physical-mapping.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();

        Assert.NotEmpty(mappingRows);

        foreach (var cells in mappingRows)
        {
            Assert.Equal(9, cells.Length);
            var sourceLines = File.ReadAllLines(FullPath(cells[1]));
            var sourceLineNumber = int.Parse(cells[2], System.Globalization.CultureInfo.InvariantCulture);

            Assert.InRange(sourceLineNumber, 1, sourceLines.Length);
            Assert.Contains(cells[6], sourceLines[sourceLineNumber - 1]);
        }
    }

    [Fact]
    public void Registry_family_coverage_must_match_TD34_and_physical_mapping()
    {
        var registryLines = File.ReadAllLines(FullPath("docs/technical-design/34-stable-numeric-code-registry.md"));
        var mappingRows = File.ReadLines(FullPath("docs/technical-design/38-code-family-physical-mapping.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();
        var coverageRows = File.ReadLines(FullPath("docs/technical-design/39-registry-family-coverage.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();

        Assert.NotEmpty(coverageRows);

        foreach (var cells in coverageRows)
        {
            Assert.Equal(9, cells.Length);
            var familyLabel = cells[0];
            var section = cells[1];
            var sourceLineNumber = int.Parse(cells[2], System.Globalization.CultureInfo.InvariantCulture);
            var sourceLine = registryLines.ElementAtOrDefault(sourceLineNumber - 1);

            Assert.NotNull(sourceLine);
            Assert.Contains(familyLabel, sourceLine);
            Assert.Contains($"## {section}.", string.Join(Environment.NewLine, registryLines.Take(sourceLineNumber)));

            var familyMappings = mappingRows
                .Where(row => string.Equals(row[5], cells[3], StringComparison.Ordinal))
                .ToArray();

            Assert.Equal(
                int.Parse(cells[5], System.Globalization.CultureInfo.InvariantCulture),
                familyMappings.Length);

            var expectedColumns = cells[6].Split("; ", StringSplitOptions.RemoveEmptyEntries)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var actualColumns = familyMappings.Select(row => row[4])
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(expectedColumns, actualColumns);

            var expectedConstraints = cells[8].Split("; ", StringSplitOptions.RemoveEmptyEntries)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            var actualConstraints = familyMappings.Select(row => row[6])
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(expectedConstraints, actualConstraints);
        }
    }

    [Fact]
    public void Code_value_predicate_parity_must_match_registry_and_physical_source()
    {
        var sourceDocuments = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["TD-32A"] = "32a-central-identity-organization-physical-schema.md",
            ["TD-32B"] = "32b-central-product-catalog-physical-schema.md",
            ["TD-32C"] = "32c-central-procurement-physical-schema.md",
            ["TD-32D"] = "32d-branch-access-offline-physical-schema.md",
            ["TD-32E"] = "32e-branch-inventory-physical-schema.md",
            ["TD-32F"] = "32f-central-pricing-promotions-physical-schema.md",
            ["TD-32G"] = "32g-branch-pos-sales-returns-physical-schema.md",
            ["TD-32H"] = "32h-payments-refunds-physical-schema.md",
            ["TD-32I"] = "32i-central-online-crm-fulfillment-physical-schema.md",
            ["TD-32J"] = "32j-operations-maintenance-audit-physical-schema.md",
            ["TD-32K"] = "32k-bilingual-product-catalog-physical-schema.md",
            ["TD-32L"] = "32l-central-inventory-physical-schema.md",
            ["TD-32M"] = "32m-branch-inventory-reconciliation-and-physical-closure.md"
        };

        var rows = File.ReadLines(FullPath("docs/technical-design/40-code-value-predicate-parity.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();

        Assert.Equal(208, rows.Length);
        Assert.Equal(
            rows.Length,
            rows.Select(cells => string.Join('\u001F', cells))
                .Distinct(StringComparer.Ordinal)
                .Count());

        foreach (var cells in rows)
        {
            Assert.Equal(9, cells.Length);
            Assert.True(sourceDocuments.TryGetValue(cells[0], out var sourceDocument),
                $"Unknown physical schema source document: {cells[0]}");

            var sourceLines = File.ReadAllLines(FullPath(
                Path.Combine("docs/technical-design", sourceDocument!)));
            var sourceLineNumber = int.Parse(
                cells[1],
                System.Globalization.CultureInfo.InvariantCulture);
            Assert.InRange(sourceLineNumber, 1, sourceLines.Length);

            var registryValues = cells[6].Split(';')
                .Select(value => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .OrderBy(value => value)
                .ToArray();
            var predicateValues = cells[7].Split(';')
                .Select(value => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .OrderBy(value => value)
                .ToArray();

            Assert.NotEmpty(registryValues);
            Assert.Equal(registryValues, predicateValues);
            Assert.Equal("Match", cells[8]);

            var physicalField = cells[3].Split('.').Last();
            var expectedPredicate = $"{physicalField} IN ({string.Join(",", predicateValues)})";
            var sourceLine = sourceLines[sourceLineNumber - 1];

            Assert.Contains(cells[5], sourceLine);
            Assert.Contains(expectedPredicate, sourceLine);
        }
    }

    [Fact]
    public void Invoice_cancellation_request_status_must_preserve_all_five_approved_codes()
    {
        const string constraintName = "CK_InvoiceCancellationRequests_RequestStatus_Code";
        const string expectedPredicate = "RequestStatus IN (1,2,3,4,5)";
        const string expectedCodes = "1;2;3;4;5";

        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md"));
        Assert.Contains("Submitted=1", physicalSchema);
        Assert.Contains("Expired=4", physicalSchema);
        Assert.Contains("Applied=5", physicalSchema);
        Assert.Contains(expectedPredicate, physicalSchema);

        var sourceIndex = File.ReadAllText(FullPath(
            "docs/technical-design/36-physical-check-constraint-source-index.md"));
        Assert.Contains(expectedPredicate, sourceIndex);

        var checkManifest = File.ReadLines(FullPath(
                "docs/technical-design/37-physical-check-source-manifest.csv"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .Single(cells => cells[3] == constraintName);
        Assert.Equal("126", checkManifest[2]);
        Assert.Contains(expectedPredicate, checkManifest[6]);

        var familyMapping = File.ReadLines(FullPath(
                "docs/technical-design/38-code-family-physical-mapping.csv"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .Single(cells => cells[6] == constraintName);
        Assert.Equal("126", familyMapping[2]);
        Assert.Equal(expectedPredicate, familyMapping[7]);

        var parityRow = File.ReadLines(FullPath(
                "docs/technical-design/40-code-value-predicate-parity.csv"))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .Single(cells => cells[5] == constraintName);
        Assert.Equal("126", parityRow[1]);
        Assert.Equal(expectedCodes, parityRow[6]);
        Assert.Equal(expectedCodes, parityRow[7]);
        Assert.Equal("Match", parityRow[8]);
    }

    [Fact]
    public void Numeric_code_predicate_values_must_match_the_approved_TD34_registry()
    {
        var registryLines = File.ReadAllLines(FullPath(
            "docs/technical-design/34-stable-numeric-code-registry.md"));
        var coverageRows = File.ReadLines(FullPath(
                "docs/technical-design/39-registry-family-coverage.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();
        var parityRows = File.ReadLines(FullPath(
                "docs/technical-design/40-code-value-predicate-parity.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(ParseCsvRow)
            .ToArray();

        var familyGroups = parityRows.GroupBy(cells => cells[4], StringComparer.Ordinal).ToArray();
        Assert.Equal(183, familyGroups.Length);

        var registryAliases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Branch PaymentSourceType subset"] = "PaymentTransactionSourceType",
            ["Branch PaymentConfirmationSource subset"] = "PaymentConfirmationSource"
        };

        foreach (var familyGroup in familyGroups)
        {
            var familyName = familyGroup.Key;
            var registryFamilyName = registryAliases.TryGetValue(familyName, out var alias)
                ? alias
                : familyName;
            var coverage = coverageRows.SingleOrDefault(cells => cells[0] == registryFamilyName)
                ?? coverageRows.Single(cells => cells[3] == registryFamilyName);

            var sourceLineNumber = int.Parse(
                coverage[2],
                System.Globalization.CultureInfo.InvariantCulture);
            Assert.InRange(sourceLineNumber, 1, registryLines.Length);
            var referencedLine = registryLines[sourceLineNumber - 1];

            var registryTableRow = registryLines.FirstOrDefault(line =>
                line.StartsWith($"| {coverage[0]} |", StringComparison.Ordinal));
            string assignments;
            if (registryTableRow is not null)
            {
                var columns = registryTableRow.Split('|');
                Assert.True(columns.Length > 2, $"Malformed TD-34 registry row: {registryTableRow}");
                assignments = columns[2];
            }
            else
            {
                var familyMarkerIndex = referencedLine.IndexOf(coverage[0], StringComparison.Ordinal);
                var assignmentStart = familyMarkerIndex >= 0
                    ? referencedLine.IndexOf(':', familyMarkerIndex)
                    : -1;
                Assert.True(assignmentStart >= 0,
                    $"TD-34 source line for {familyName} does not expose its numeric assignments: {referencedLine}");

                var assignmentEnd = referencedLine.IndexOf(';', assignmentStart + 1);
                if (assignmentEnd < 0)
                    assignmentEnd = referencedLine.IndexOf('.', assignmentStart + 1);
                if (assignmentEnd < 0)
                    assignmentEnd = referencedLine.Length;

                assignments = referencedLine[(assignmentStart + 1)..assignmentEnd].Trim();
            }

            var registryCodes = Regex.Matches(assignments, @"=\s*(\d+)")
                .Cast<Match>()
                .Select(match => int.Parse(
                    match.Groups[1].Value,
                    System.Globalization.CultureInfo.InvariantCulture))
                .Distinct()
                .OrderBy(value => value)
                .ToArray();
            Assert.NotEmpty(registryCodes);

            var declaredCodes = familyGroup
                .SelectMany(cells => cells[6].Split(';'))
                .Select(value => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .Distinct()
                .OrderBy(value => value)
                .ToArray();
            var physicalCodes = familyGroup
                .SelectMany(cells => cells[7].Split(';'))
                .Select(value => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture))
                .Distinct()
                .OrderBy(value => value)
                .ToArray();

            Assert.Equal(declaredCodes, physicalCodes);
            if (registryAliases.ContainsKey(familyName))
            {
                Assert.All(declaredCodes, value => Assert.Contains(value, registryCodes));
            }
            else
            {
                Assert.Equal(registryCodes, declaredCodes);
            }
        }
    }

    [Fact]
    public void All_seventeen_procurement_gap_tables_must_have_physical_column_definitions()
    {
        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32c-central-procurement-physical-schema.md"));
        var tables = new[]
        {
            "procurement.Suppliers",
            "procurement.SupplierReturnTerms",
            "procurement.PurchaseRequests",
            "procurement.PurchaseRequestDecisions",
            "procurement.PurchaseRequestDecisionLines",
            "procurement.PurchaseOrders",
            "procurement.PurchaseReceipts",
            "procurement.PurchaseReceiptLines",
            "procurement.PurchaseReceiptDecisions",
            "procurement.PurchaseReceiptDecisionLines",
            "procurement.SupplierInvoices",
            "procurement.SupplierInvoiceMatchLines",
            "procurement.SupplierInvoiceDiscrepancies",
            "procurement.SupplierReturns",
            "procurement.SupplierReturnLines",
            "procurement.SupplierReturnEvents",
            "procurement.SupplierReturnSettlements"
        };

        Assert.Equal(17, tables.Length);
        var lines = physicalSchema.Split('\n');
        foreach (var table in tables)
        {
            var headingIndex = Array.FindIndex(
                lines,
                line => Regex.IsMatch(line, @"^#{2,4}\s") && line.Contains(table, StringComparison.Ordinal));
            Assert.True(headingIndex >= 0, $"Missing physical table heading: {table}");

            var endIndex = headingIndex + 1;
            while (endIndex < lines.Length && !Regex.IsMatch(lines[endIndex], @"^#{2,4}\s"))
                endIndex++;

            var section = string.Join('\n', lines[headingIndex..endIndex]);
            Assert.Contains("| Column | SQL Server type | Null | Rule |", section, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Procurement_physical_mapping_gap_ledger_must_be_closed_without_closing_global_audit()
    {
        var review = File.ReadAllText(FullPath(
            "docs/technical-design/24-comprehensive-database-schema-consistency-review.md"));

        Assert.Contains("## 14.43 Procurement gap-ledger closure", review);
        Assert.Contains("§14.30A / §14.31A — supplier-return source lineage", review);
        Assert.Contains("§14.37A — row-local and aggregate supplier-return enforcement", review);
        Assert.Contains("§14.38A / §14.39A — Procurement physical table-shape inventory", review);
        Assert.Contains("No Procurement table-shape mapping remains open", review);
        Assert.Contains("does not certify the global 228-table audit", review);
        Assert.Contains("No EF Core mapping, DbContext, DDL, migration or persistence implementation is authorized", review);
    }

    [Fact]
    public void Supplier_invoice_approval_must_enforce_strict_three_way_matching()
    {
        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32c-central-procurement-physical-schema.md"));

        Assert.Contains("SupplierInvoiceMatchLines", physicalSchema);
        Assert.Contains("PurchaseOrderLineId IS NOT NULL", physicalSchema);
        Assert.Contains("A receipt line with no PurchaseOrderLineId is an exceptional receipt and is never eligible for three-way matching", physicalSchema);
        Assert.Contains("aggregate matched quantity cannot exceed invoiced quantity, received quantity, or remaining approved PO line quantity", physicalSchema);
        Assert.Contains("Invoice/PO/receipt currency must agree", physicalSchema);
        Assert.Contains("Price tolerance is not implicit", physicalSchema);
        Assert.Contains("Supplier payment approval remains blocked until every invoice line has valid PO/receipt coverage", physicalSchema);
        Assert.Contains("CK_SupplierInvoiceMatchLines_POReceiptLine_Required", physicalSchema);
    }

    [Fact]
    public void Supplier_return_physical_mapping_must_preserve_batch_lineage_and_reservations()
    {
        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32c-central-procurement-physical-schema.md"));

        Assert.Contains("FK_SupplierReturnLines_Batch_Receipt_Product_Unit", physicalSchema);
        Assert.Contains("FK_SupplierReturnLines_CentralBatch_Receipt_Product_Unit", physicalSchema);
        Assert.Contains("same Branch, exact source batch, original receipt line and product/unit", physicalSchema);
        Assert.Contains("Active return quantity is the sum of lines under Requested, UnderReview, Approved and Prepared returns", physicalSchema);
        Assert.Contains("Available stock for POS sales, online reservations, transfers, disposal and supplier returns must exclude active supplier-return reservations", physicalSchema);
        Assert.Contains("CK_SupplierReturnSettlements_SettlementAmount_ByMethod", physicalSchema);
        Assert.Contains("CK_SupplierReturnSettlements_Confirmed_RequiresEvidence", physicalSchema);
        Assert.Contains("Confirming a settlement and transitioning the parent return to Settled are one Central transaction", physicalSchema);
    }

    [Fact]
    public void Pricing_and_POS_row_local_check_sources_must_match_TD36_and_TD37_registries()
    {
        static Dictionary<string, string> ReadSectionRows(string relativePath, string heading, Func<string, bool> include)
        {
            var lines = File.ReadAllLines(FullPath(relativePath));
            var start = Array.FindIndex(lines, line => line.StartsWith(heading, StringComparison.Ordinal));
            Assert.True(start >= 0, $"Missing source section {heading} in {relativePath}");
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var index = start + 1; index < lines.Length && !lines[index].StartsWith("## ", StringComparison.Ordinal); index++)
            {
                if (!lines[index].StartsWith("|", StringComparison.Ordinal) || !lines[index].Contains("CK_", StringComparison.Ordinal))
                    continue;
                var cells = lines[index].Split('|').Select(cell => cell.Trim()).ToArray();
                if (cells.Length < 6)
                    continue;
                var table = cells[2].Trim('`');
                var name = cells[3].Trim('`');
                var predicate = cells[4].Trim('`');
                if (include(table))
                    rows.Add(name, predicate);
            }

            return rows;
        }

        var pricing = ReadSectionRows(
            "docs/technical-design/32f-central-pricing-promotions-physical-schema.md",
            "## 14.",
            _ => true);
        var pos = ReadSectionRows(
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md",
            "## 20.",
            table => table.StartsWith("sales.", StringComparison.Ordinal));

        Assert.Equal(22, pricing.Count);
        Assert.Equal(12, pos.Count);

        var sourceIndex = File.ReadAllText(FullPath("docs/technical-design/36-physical-check-constraint-source-index.md"));
        var manifestRows = File.ReadAllLines(FullPath("docs/technical-design/37-physical-check-source-manifest.csv"))
            .Skip(1)
            .Select(ParseCsvRow)
            .Where(fields => fields.Length >= 7)
            .GroupBy(fields => fields[3], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[6]).ToArray(), StringComparer.Ordinal);

        foreach (var pair in pricing.Concat(pos))
        {
            Assert.Contains(pair.Key, sourceIndex, StringComparison.Ordinal);
            Assert.Contains(pair.Value, sourceIndex, StringComparison.Ordinal);
            Assert.True(manifestRows.TryGetValue(pair.Key, out var statements),
                $"TD-37 is missing {pair.Key}.");
            Assert.Contains(statements!, statement => statement.Contains(pair.Value, StringComparison.Ordinal));
        }
    }


    [Fact]
    public void Every_TD32C_procurement_check_must_be_covered_by_a_SQL_Server_2025_test_source()
    {
        var physicalSchema = File.ReadAllText(FullPath(
            "docs/technical-design/32c-central-procurement-physical-schema.md"));
        var expected = Regex.Matches(physicalSchema, @"CK_[A-Za-z0-9_]+")
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(77, expected.Count);

        var testSources = new[]
        {
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/ProcurementRowLocalCheckContractTests.cs",
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/ProcurementPayloadContractTests.cs",
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/ProcurementNumericCodeCheckContractTests.cs",
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/ProcurementReceiptRowCheckContractTests.cs",
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/ProcurementRemainingRowCheckContractTests.cs",
            "tests/PhysicalSchema.SqlServer2025.IntegrationTests/SupplierReturnRowLocalChecksContractTests.cs"
        };

        var covered = testSources
            .SelectMany(path => Regex.Matches(
                    File.ReadAllText(FullPath(path)),
                    @"CK_[A-Za-z0-9_]+")
                .Select(match => match.Value))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Empty(expected.Except(covered));
        Assert.Empty(covered.Except(expected));
    }

    [Fact]
    public void Product_catalog_and_procurement_check_sources_must_match_TD36_and_TD37_registries()
    {
        static Dictionary<string, string> ReadProductCatalogRows(string heading)
        {
            var lines = File.ReadAllLines(FullPath("docs/technical-design/32b-central-product-catalog-physical-schema.md"));
            var start = Array.FindIndex(lines, line => line.StartsWith(heading, StringComparison.Ordinal));
            Assert.True(start >= 0, $"Missing Product Catalog CHECK section {heading}.");
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);

            for (var index = start + 1; index < lines.Length && !lines[index].StartsWith("### ", StringComparison.Ordinal)
                && !lines[index].StartsWith("## ", StringComparison.Ordinal); index++)
            {
                if (!lines[index].StartsWith("|", StringComparison.Ordinal))
                    continue;

                var cells = lines[index].Split('|').Select(cell => cell.Trim()).ToArray();
                if (heading == "### 16.1 Row-local CHECK constraints")
                {
                    if (cells.Length < 4 || !cells[2].StartsWith("`CK_", StringComparison.Ordinal))
                        continue;

                    rows.Add(cells[2].Trim('`'), cells[3].Trim('`'));
                }
                else
                {
                    if (cells.Length < 4 || !cells[2].StartsWith("`CK_", StringComparison.Ordinal))
                        continue;

                    var columns = Regex.Matches(cells[3], @"`(?<column>[A-Za-z0-9_]+)`")
                        .Select(match => match.Groups["column"].Value)
                        .ToArray();
                    Assert.Equal(2, columns.Length);
                    var (arabic, english) = (columns[0], columns[1]);
                    rows.Add(cells[2].Trim('`'),
                        $"({arabic} IS NULL AND {english} IS NULL) OR ({arabic} IS NOT NULL AND {english} IS NOT NULL)");
                }
            }

            return rows;
        }

        var productCatalog = ReadProductCatalogRows("### 16.1 Row-local CHECK constraints")
            .Concat(ReadProductCatalogRows("### 16.2 Localized-pair CHECK constraints"))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        Assert.Equal(17, productCatalog.Count);

        var sourceIndex = File.ReadAllText(FullPath("docs/technical-design/36-physical-check-constraint-source-index.md"));
        var manifestRows = File.ReadAllLines(FullPath("docs/technical-design/37-physical-check-source-manifest.csv"))
            .Skip(1)
            .Select(ParseCsvRow)
            .Where(fields => fields.Length >= 7)
            .GroupBy(fields => fields[3], StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(fields => fields[6]).ToArray(), StringComparer.Ordinal);

        foreach (var pair in productCatalog)
        {
            Assert.Contains(pair.Key, sourceIndex, StringComparison.Ordinal);
            Assert.Contains(pair.Value, sourceIndex, StringComparison.Ordinal);
            Assert.True(manifestRows.TryGetValue(pair.Key, out var statements), $"TD-37 is missing {pair.Key}.");
            Assert.NotEmpty(statements!);
        }

        foreach (var sourcePath in new[]
        {
            "docs/technical-design/32a-central-identity-organization-physical-schema.md",
            "docs/technical-design/32b-central-product-catalog-physical-schema.md",
            "docs/technical-design/32c-central-procurement-physical-schema.md",
            "docs/technical-design/32d-branch-access-offline-physical-schema.md",
            "docs/technical-design/32e-branch-inventory-physical-schema.md",
            "docs/technical-design/32f-central-pricing-promotions-physical-schema.md",
            "docs/technical-design/32g-branch-pos-sales-returns-physical-schema.md",
            "docs/technical-design/32h-payments-refunds-physical-schema.md",
            "docs/technical-design/32i-central-online-crm-fulfillment-physical-schema.md",
            "docs/technical-design/32j-operations-maintenance-audit-physical-schema.md",
            "docs/technical-design/32k-bilingual-product-catalog-physical-schema.md",
            "docs/technical-design/32l-central-inventory-physical-schema.md",
            "docs/technical-design/32m-branch-inventory-reconciliation-and-physical-closure.md"
        })
        {
            var source = File.ReadAllText(FullPath(sourcePath));
            var sourceNames = Regex.Matches(source, @"CK_[A-Za-z0-9_]+")
                .Select(match => match.Value)
                .Distinct(StringComparer.Ordinal);

            foreach (var name in sourceNames)
            {
                Assert.Contains(name, sourceIndex, StringComparison.Ordinal);
                Assert.True(manifestRows.ContainsKey(name), $"TD-37 is missing source CHECK {name} from {sourcePath}.");
            }
        }
    }

    private static string[] ParseCsvRow(string line)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var insideQuotes = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (insideQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }

                continue;
            }

            if (character == ',' && !insideQuotes)
            {
                fields.Add(field.ToString());
                field.Clear();
                continue;
            }

            field.Append(character);
        }

        fields.Add(field.ToString());
        return fields.ToArray();
    }

    private static void AssertProjectReferences(string projectRelativePath, params string[] expectedReferences)
    {
        var projectPath = FullPath(projectRelativePath);
        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        var project = XDocument.Load(projectPath);

        var actualReferences = project.Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element =>
            {
                var include = (string?)element.Attribute("Include")
                    ?? throw new InvalidOperationException($"ProjectReference without Include in {projectRelativePath}");
                var absolutePath = Path.GetFullPath(Path.Combine(projectDirectory, include));
                return Path.GetRelativePath(Root, absolutePath).Replace('\\', '/');
            })
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        var expected = expectedReferences.OrderBy(path => path, StringComparer.Ordinal).ToArray();
        Assert.Equal(expected, actualReferences);
    }

    private static void AssertPhysicalTableColumnCoverage(
        string schema,
        string inventoryRelativePath,
        IReadOnlyCollection<string> schemaDocuments,
        int expectedTableCount,
        IReadOnlyCollection<string>? excludedTables = null)
    {
        var tablePattern = $@"^\|\s*`(?<table>{Regex.Escape(schema)}\.[A-Za-z][A-Za-z0-9_]*)`\s*\|";
        var inventoryTables = Regex.Matches(
                File.ReadAllText(FullPath(inventoryRelativePath)),
                tablePattern,
                RegexOptions.Multiline)
            .Select(match => match.Groups["table"].Value)
            .ToHashSet(StringComparer.Ordinal);

        if (excludedTables is not null)
            inventoryTables.ExceptWith(excludedTables);

        Assert.Equal(expectedTableCount, inventoryTables.Count);

        var definedTables = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relativePath in schemaDocuments)
        {
            var lines = File.ReadAllLines(FullPath(relativePath));
            for (var index = 0; index < lines.Length; index++)
            {
                if (!Regex.IsMatch(lines[index], @"^#{2,4}\s"))
                    continue;

                var headingTables = Regex.Matches(
                        lines[index],
                        $@"{Regex.Escape(schema)}\.[A-Za-z][A-Za-z0-9_]*")
                    .Select(match => match.Value)
                    .ToHashSet(StringComparer.Ordinal);
                var currentSchema = schema;

                foreach (Match match in Regex.Matches(
                             lines[index],
                             @"`(?<name>[A-Za-z][A-Za-z0-9]*(?:\.[A-Za-z][A-Za-z0-9_]*)?)`"))
                {
                    var name = match.Groups["name"].Value;
                    var separatorIndex = name.IndexOf('.');
                    if (separatorIndex >= 0)
                    {
                        currentSchema = name[..separatorIndex];
                        headingTables.Add(name);
                    }
                    else if (currentSchema == schema && char.IsUpper(name[0]))
                    {
                        headingTables.Add($"{currentSchema}.{name}");
                    }
                }

                headingTables.IntersectWith(inventoryTables);
                if (headingTables.Count == 0)
                    continue;

                var endIndex = index + 1;
                while (endIndex < lines.Length && !Regex.IsMatch(lines[endIndex], @"^#{2,4}\s"))
                    endIndex++;

                var section = string.Join(Environment.NewLine, lines[index..endIndex]);
                var columnTableCount = Regex.Matches(
                    section,
                    @"^\|\s*Column\s*\|\s*SQL Server type\s*\|\s*Null\s*\|\s*(?:Rule|Notes)\s*\|",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase).Count;

                if (columnTableCount == 0)
                    continue;

                Assert.True(
                    columnTableCount >= headingTables.Count,
                    $"{relativePath} heading '{lines[index]}' names {headingTables.Count} {schema} tables but defines only {columnTableCount} column tables.");

                definedTables.UnionWith(headingTables);
            }
        }

        var missingTables = inventoryTables
            .Except(definedTables, StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Empty(missingTables);
    }

    private static string FullPath(string relativePath) => Path.Combine(Root, relativePath);

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory()); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SupermarketSystem.sln")))
                return directory.FullName;

        throw new DirectoryNotFoundException("Could not locate SupermarketSystem.sln to run architecture tests.");
    }
}
