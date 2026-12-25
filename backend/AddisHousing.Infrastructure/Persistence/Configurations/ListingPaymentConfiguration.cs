using AddisHousing.Domain.Entities;
using AddisHousing.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class ListingPaymentConfiguration : IEntityTypeConfiguration<ListingPayment>
{
    public void Configure(EntityTypeBuilder<ListingPayment> builder)
    {
        builder.ToTable("ListingPayments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TxRef).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.TxRef).IsUnique();

        builder.Property(x => x.BaseAmountEtb).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.TierAddOnAmountEtb).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.ExpressAddOnAmountEtb).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.AmountEtb).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(x => x.Currency).IsRequired().HasMaxLength(10).HasDefaultValue("ETB");
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(PaymentStatus.Pending);
        builder.Property(x => x.CheckoutUrl).HasMaxLength(500);

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
