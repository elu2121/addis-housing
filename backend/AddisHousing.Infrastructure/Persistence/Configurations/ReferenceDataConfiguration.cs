using AddisHousing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AddisHousing.Infrastructure.Persistence.Configurations;

public class PropertyTypeConfiguration : IEntityTypeConfiguration<PropertyType>
{
    public void Configure(EntityTypeBuilder<PropertyType> builder)
    {
        builder.ToTable("PropertyTypes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NameEn).IsRequired().HasMaxLength(100);
        builder.Property(x => x.NameAm).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.NameEn).IsUnique();

        builder.HasData(
            new PropertyType { Id = 1, NameEn = "House", NameAm = "ቤት" },
            new PropertyType { Id = 2, NameEn = "Apartment", NameAm = "አፓርታማ" },
            new PropertyType { Id = 3, NameEn = "Condominium", NameAm = "ኮንዶሚኒየም" },
            new PropertyType { Id = 4, NameEn = "Studio", NameAm = "ስቱዲዮ" },
            new PropertyType { Id = 5, NameEn = "Private Room", NameAm = "የግል ክፍል" },
            new PropertyType { Id = 6, NameEn = "Shared Room", NameAm = "የጋራ ክፍል" },
            new PropertyType { Id = 7, NameEn = "Office", NameAm = "ቢሮ" },
            new PropertyType { Id = 8, NameEn = "Shop", NameAm = "ሱቅ" },
            new PropertyType { Id = 9, NameEn = "Warehouse", NameAm = "መጋዘን" },
            new PropertyType { Id = 10, NameEn = "Event Hall", NameAm = "የዝግጅት አዳራሽ" },
            new PropertyType { Id = 11, NameEn = "Short-term/Serviced", NameAm = "የአጭር ጊዜ / አገልግሎት ያለው" },
            new PropertyType { Id = 12, NameEn = "Other", NameAm = "ሌላ" }
        );
    }
}

public class NeighborhoodConfiguration : IEntityTypeConfiguration<Neighborhood>
{
    public void Configure(EntityTypeBuilder<Neighborhood> builder)
    {
        builder.ToTable("Neighborhoods");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SubCity).IsRequired().HasMaxLength(100);
        builder.Property(x => x.NameEn).IsRequired().HasMaxLength(100);
        builder.Property(x => x.NameAm).IsRequired().HasMaxLength(100);
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        builder.HasData(
            new Neighborhood { Id = 1, SubCity = "Bole", NameEn = "Bole", NameAm = "ቦሌ", IsActive = true },
            new Neighborhood { Id = 2, SubCity = "Bole", NameEn = "CMC", NameAm = "ሲኤምሲ", IsActive = true },
            new Neighborhood { Id = 3, SubCity = "Bole", NameEn = "Ayat", NameAm = "አያት", IsActive = true },
            new Neighborhood { Id = 4, SubCity = "Yeka", NameEn = "Megenagna", NameAm = "መገናኛ", IsActive = true },
            new Neighborhood { Id = 5, SubCity = "Kirkos", NameEn = "Kazanchis", NameAm = "ካዛንቺስ", IsActive = true },
            new Neighborhood { Id = 6, SubCity = "Arada", NameEn = "Piassa", NameAm = "ፒያሳ", IsActive = true },
            new Neighborhood { Id = 7, SubCity = "Addis Ketema", NameEn = "Merkato", NameAm = "መርካቶ", IsActive = true },
            new Neighborhood { Id = 8, SubCity = "Lideta", NameEn = "Mexico", NameAm = "ሜክሲኮ", IsActive = true },
            new Neighborhood { Id = 9, SubCity = "Nifas Silk-Lafto", NameEn = "Sarbet", NameAm = "ሳርቤት", IsActive = true },
            new Neighborhood { Id = 10, SubCity = "Nifas Silk-Lafto", NameEn = "Lebu", NameAm = "ለቡ", IsActive = true },
            new Neighborhood { Id = 11, SubCity = "Nifas Silk-Lafto", NameEn = "Saris", NameAm = "ሳሪስ", IsActive = true },
            new Neighborhood { Id = 12, SubCity = "Nifas Silk-Lafto", NameEn = "Old Airport", NameAm = "ኦልድ ኤርፖርት", IsActive = true },
            new Neighborhood { Id = 13, SubCity = "Lemi Kura", NameEn = "Summit", NameAm = "ሰሚት", IsActive = true }
        );
    }
}

public class FacilityConfiguration : IEntityTypeConfiguration<Facility>
{
    public void Configure(EntityTypeBuilder<Facility> builder)
    {
        builder.ToTable("Facilities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.NameEn).IsRequired().HasMaxLength(100);
        builder.Property(x => x.NameAm).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.NameEn).IsUnique();

        builder.HasData(
            new Facility { Id = 1, NameEn = "Water Tank", NameAm = "የውሃ ታንከር" },
            new Facility { Id = 2, NameEn = "Parking", NameAm = "የመኪና ማቆሚያ" },
            new Facility { Id = 3, NameEn = "Backup Generator", NameAm = "ጀነሬተር" },
            new Facility { Id = 4, NameEn = "Wi-Fi / Internet", NameAm = "ዋይፋይ / ኢንተርኔት" },
            new Facility { Id = 5, NameEn = "24/7 Security", NameAm = "የ24 ሰዓት ጥበቃ" },
            new Facility { Id = 6, NameEn = "Furnished", NameAm = "የቤት እቃ ያለው" },
            new Facility { Id = 7, NameEn = "Kitchen", NameAm = "ማብሰያ ክፍል" },
            new Facility { Id = 8, NameEn = "Balcony", NameAm = "በረንዳ" },
            new Facility { Id = 9, NameEn = "Elevator", NameAm = "ሊፍት" },
            new Facility { Id = 10, NameEn = "Laundry Area", NameAm = "የልብስ ማጠቢያ ቦታ" }
        );
    }
}
