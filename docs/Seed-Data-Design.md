# Addis Housing — Seed Data Design (SRS v1.5)

Per [docs/SRS.md](SRS.md) (`FR-LIST-04`, `BR-01`, `BR-09`, Section 2.5) and [docs/RULES.md](RULES.md), reference data is **seeded via EF Core migrations** with no Admin management screens in Phase 1.

> **Note:** This list is a draft for MVP development, not a complete or official Addis Ababa administrative directory. Sub-cities marked **"to verify"** and all Amharic names require native-speaker and local review before final release.

## 1. Seeding Strategy (EF Core)
- **Reference data (`PropertyType`, `Neighborhood`, `Facility`):** Seeded using `HasData(...)` with fixed `int` IDs inside the `AddisHousing.Infrastructure` entity configurations, and applied via EF Core migrations.
- **Seeded Admin account:** Created by a startup seeder (not `HasData`) that reads the initial Admin password from `.NET user-secrets` (or environment configuration), ensuring no secrets are committed to source control.
- **Demo data (later):** Sample listings, seekers, owners, and Housing Needs for evaluation/demonstration will be added in a separate development-only seeder after core modules are built.

## 2. Property Types (Fixed List — `FR-LIST-04`)

| Id | NameEn | NameAm *(review)* |
|---|---|---|
| 1 | House | ቤት |
| 2 | Apartment | አፓርታማ |
| 3 | Condominium | ኮንዶሚኒየም |
| 4 | Studio | ስቱዲዮ |
| 5 | Private Room | የግል ክፍል |
| 6 | Shared Room | የጋራ ክፍል |
| 7 | Office | ቢሮ |
| 8 | Shop | ሱቅ |
| 9 | Warehouse | መጋዘን |
| 10 | Event Hall | የዝግጅት አዳራሽ |
| 11 | Short-term/Serviced | የአጭር ጊዜ / አገልግሎት ያለው |
| 12 | Other | ሌላ |

## 3. Addis Ababa Neighborhoods (Controlled List — `BR-01`)

| Id | SubCity | NameEn | NameAm *(review)* | Verified |
|---|---|---|---|---|
| 1 | Bole *(to verify)* | Bole | ቦሌ | No |
| 2 | Bole *(to verify)* | CMC | ሲኤምሲ | No |
| 3 | Bole *(to verify)* | Ayat | አያት | No |
| 4 | Yeka *(to verify)* | Megenagna | መገናኛ | No |
| 5 | Kirkos *(to verify)* | Kazanchis | ካዛንቺስ | No |
| 6 | Arada *(to verify)* | Piassa | ፒያሳ | No |
| 7 | Addis Ketema *(to verify)* | Merkato | መርካቶ | No |
| 8 | Lideta *(to verify)* | Mexico | ሜክሲኮ | No |
| 9 | Nifas Silk-Lafto *(to verify)* | Sarbet | ሳርቤት | No |
| 10 | Nifas Silk-Lafto *(to verify)* | Lebu | ለቡ | No |
| 11 | Nifas Silk-Lafto *(to verify)* | Saris | ሳሪስ | No |
| 12 | Nifas Silk-Lafto *(to verify)* | Old Airport | ኦልድ ኤርፖርት | No |
| 13 | Lemi Kura *(to verify)* | Summit | ሰሚት | No |

## 4. Facilities (Required/Preferred Matching — `FR-NEED-01`)

| Id | NameEn | NameAm *(review)* |
|---|---|---|
| 1 | Water Tank | የውሃ ታንከር |
| 2 | Parking | የመኪና ማቆሚያ |
| 3 | Backup Generator | ጀነሬተር |
| 4 | Wi-Fi / Internet | ዋይፋይ / ኢንተርኔት |
| 5 | 24/7 Security | የ24 ሰዓት ጥበቃ |
| 6 | Furnished | የቤት እቃ ያለው |
| 7 | Kitchen | ማብሰያ ክፍል |
| 8 | Balcony | በረንዳ |
| 9 | Elevator | ሊፍት |
| 10 | Laundry Area | የልብስ ማጠቢያ ቦታ |


## Additional areas (added by decision)

These areas are included because Addis Ababa residents commonly list and
search for housing there. Administrative boundary status is disputed or
changing for some of them. Assumption for mentor confirmation.

| Id | SubCity | NameEn | NameAm | Verified |
|---|---|---|---|---|
| 25 | Akaki Kaliti *(to verify)* | Koye Feche | ቆየ ፈጬ *(review)* | No |
| 26 | Akaki Kaliti *(to verify)* | Tulu Dimtu | *(to add, review)* | No |
| 27 | Akaki Kaliti *(to verify)* | Kilinto | *(to add, review)* | No |