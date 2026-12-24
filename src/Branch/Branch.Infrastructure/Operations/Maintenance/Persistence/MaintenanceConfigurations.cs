using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Branch.Infrastructure.Operations.Maintenance.Persistence;

/// <summary>
/// يمثّل إعداد المرجع المحلي للأصل القابل للصيانة بقيود النوع والحالة والفهرس الفريد للكود داخل الفرع.
/// </summary>
public sealed class BranchMaintainableAssetProjectionConfiguration
    : IEntityTypeConfiguration<BranchMaintainableAssetProjection>
{
    public void Configure(EntityTypeBuilder<BranchMaintainableAssetProjection> builder)
    {
        builder.ToTable("MaintainableAssets", "maintenance", table =>
        {
            table.HasCheckConstraint("CK_MaintainableAssets_AssetType_Code", "[AssetType] IN (1,2,3,4,5,6)");
            table.HasCheckConstraint("CK_MaintainableAssets_AssetStatus_Code", "[AssetStatus] IN (1,2,3)");
        });
        builder.HasKey(x => x.MaintainableAssetId).HasName("PK_MaintainableAssets");
        builder.Property(x => x.MaintainableAssetId).ValueGeneratedNever();
        builder.Property(x => x.AssetCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.AssetType).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.SerialNumber).HasMaxLength(100);
        builder.Property(x => x.LocationDescription).HasMaxLength(300).IsRequired();
        builder.Property(x => x.AssetStatus).IsRequired();
        builder.Property(x => x.RegisteredAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasAlternateKey(x => new { x.BranchId, x.MaintainableAssetId })
            .HasName("AK_MaintainableAssets_BranchId_MaintainableAssetId");
        builder.HasIndex(x => new { x.BranchId, x.AssetCode }).IsUnique()
            .HasDatabaseName("UX_MaintainableAssets_BranchId_AssetCode");
    }
}

/// <summary>
/// يمثّل إعداد طلب الصيانة المحلي بقيود الأولوية والحالة والمرجع الاختياري للأصل وعلاقاته المحلية.
/// </summary>
public sealed class BranchMaintenanceRequestProjectionConfiguration
    : IEntityTypeConfiguration<BranchMaintenanceRequestProjection>
{
    public void Configure(EntityTypeBuilder<BranchMaintenanceRequestProjection> builder)
    {
        builder.ToTable("MaintenanceRequests", "maintenance", table =>
        {
            table.HasCheckConstraint("CK_MaintenanceRequests_Urgency_Code", "[Urgency] IN (1,2,3,4)");
            table.HasCheckConstraint("CK_MaintenanceRequests_RequestStatus_Code",
                "[RequestStatus] IN (1,2,3,4,5,6,7,8)");
        });
        builder.HasKey(x => x.MaintenanceRequestId).HasName("PK_MaintenanceRequests");
        builder.Property(x => x.MaintenanceRequestId).ValueGeneratedNever();
        builder.Property(x => x.RequestNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.MaintainableAssetId);
        builder.Property(x => x.AssetDescription).HasMaxLength(200).IsRequired();
        builder.Property(x => x.LocationDescription).HasMaxLength(300).IsRequired();
        builder.Property(x => x.FaultDescription).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Urgency).IsRequired();
        builder.Property(x => x.RequestStatus).IsRequired();
        builder.Property(x => x.RequestedByEmployeeId).IsRequired();
        builder.Property(x => x.RequestedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion().IsRequired();

        builder.HasOne<BranchMaintainableAssetProjection>().WithMany()
            .HasForeignKey(x => x.MaintainableAssetId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<BranchMaintainableAssetProjection>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.MaintainableAssetId })
            .HasPrincipalKey(x => new { x.BranchId, x.MaintainableAssetId })
            .OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>
/// يمثّل إعداد بيانات مستند الصيانة المحلي بالمرجع الإلزامي لطلب الصيانة دون قيد نوع في الفرع.
/// </summary>
public sealed class BranchMaintenanceDocumentProjectionConfiguration
    : IEntityTypeConfiguration<BranchMaintenanceDocumentProjection>
{
    public void Configure(EntityTypeBuilder<BranchMaintenanceDocumentProjection> builder)
    {
        builder.ToTable("MaintenanceDocuments", "maintenance");
        builder.HasKey(x => x.MaintenanceDocumentId).HasName("PK_MaintenanceDocuments");
        builder.Property(x => x.MaintenanceDocumentId).ValueGeneratedNever();
        builder.Property(x => x.MaintenanceRequestId).IsRequired();
        builder.Property(x => x.DocumentType).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.UploadedByUserId).IsRequired();
        builder.Property(x => x.UploadedAtUtc).HasColumnType("datetime2(3)").IsRequired();
        builder.Property(x => x.DocumentHash).HasColumnType("binary(32)").IsRequired();

        builder.HasOne<BranchMaintenanceRequestProjection>().WithMany()
            .HasForeignKey(x => x.MaintenanceRequestId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
