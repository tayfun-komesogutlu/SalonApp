# SalonApp — Proje Mimari ve Geliştirme Kuralları (GEMINI.md)

Bu dosya, Kadın Kuaför Salonu Yönetim Uygulaması (`SalonApp`) geliştirilirken AI kodlama asistanının **her zaman uyması gereken** mimari, kod kalitesi ve tasarım kurallarını tanımlar.

## 1. Proje Özeti ve Teknoloji Yığını
- **Runtime:** .NET 8 (LTS)
- **Mimari:** 3 Katmanlı Clean Architecture (Modular Monolith)
    - `SalonApp.Core` → Saf C#, Entity'ler, Enum'lar, Interface'ler. Dış paket bağımlılığı **yasaktır**.
    - `SalonApp.Infrastructure` → Veri erişimi, dosya depolama, arka plan görevleri, harici entegrasyonlar.
    - `SalonApp.Web` → Blazor Web App (`Interactive Server`), MudBlazor UI, Localization, Cookie Auth.
- **Veritabanı & ORM:** SQLite (`PRAGMA journal_mode=WAL;`) + **Dapper** (EF Core kullanılmaz).
- **UI & Çoklu Dil:** **MudBlazor** (PC, tablet/dokunmatik ve mobil uyumlu).
    - Varsayılan dil: **Türkçe (`tr-TR`)**
    - Desteklenen ek diller: **İngilizce (`en-US`)** ve **Rusça (`ru-RU`)** (`.resx` ile).
    - Para birimi UI dilinden bağımsız olarak sabit **TL (`₺`)** formatında gösterilir.
- **Görsel Depolama:** Fotoğraflar veritabanında `BLOB` olarak **tutulmaz**. Diskte `Data/Uploads/customers/{customerId}/` altında maksimum `1280px` ve `WebP` formatına sıkıştırılarak saklanır; DB'de sadece göreli yol (`customers/12/xxx.webp`) tutulur.
- **Yedekleme:** `DailyBackupService` (`BackgroundService`) `Microsoft.Data.Sqlite`'ın `BackupDatabase()` metoduyla tutarlı günlük yedek alır (`Data/Backups/`).

---

## 2. Clean Code, SOLID ve Tasarım Prensipleri
Her yeni sınıf, servis veya Razor bileşeni yazılırken şu kurallar uygulanır:

- **SOLID Prensipleri:**
    - **SRP (Single Responsibility):** Bir sınıf veya metodun tek bir sorumluluğu olmalıdır. SQL sorgusu, dosya sıkıştırma ve UI state yönetimi asla aynı sınıfta birleştirilmez.
    - **OCP (Open/Closed):** Yeni bir depolama sağlayıcısı (ör. Supabase Storage) veya yeni bir veritabanı (PostgreSQL) eklendiğinde mevcut iş mantığı değiştirilmeden yeni implementasyon eklenebilmelidir.
    - **LSP & ISP (Liskov & Interface Segregation):** Şişman arayüzler yerine amaca özel küçük arayüzler (`ICustomerRepository`, `IAppointmentRepository`, `IProductRepository`, `IFileStorageService`) kullanılır.
    - **DIP (Dependency Inversion):** `SalonApp.Web` ve iş mantığı katmanları asla somut `Infrastructure` sınıflarına değil, `Core`'daki `interface`'lere bağımlı olur.
- **Clean Code Standartları:**
    - Anlamlı, açıklayıcı İngilizce sınıf/metot/değişken isimleri kullanılır (UI metinleri `.resx` ile TR/EN/RU olur).
    - Metotlar kısa, okunabilir ve tek bir işi yapan yapıda olmalıdır.
    - Sihirli sayılar/string'ler (`magic numbers/strings`) yerine `Enum` ve `const` değerler kullanılır.
    - Asenkron I/O işlemlerinde her zaman `async / await` ve mümkünse `CancellationToken` kullanılır.
    - Dapper sorgularında SQL Injection'a karşı **kesinlikle parametreli sorgu** (`@Param`) kullanılır; string birleştirme yasaktır.
    - Hata yakalamada boş `catch` blokları yasaktır; anlamlı loglama ve kullanıcıya anlaşılır mesaj dönülür.
- **Kullanılacak Tasarım Desenleri (Design Patterns):**
    - **Repository Pattern:** Tüm veritabanı erişimi `I*Repository` arayüzleri arkasında soyutlanır.
    - **Factory Pattern:** SQLite bağlantıları `IDbConnectionFactory` üzerinden (`WAL` modu aktif edilerek) üretilir.
    - **Options Pattern:** Dosya yolları, yedekleme saati, görsel maksimum boyutu gibi ayarlar `appsettings.json` üzerinden `IOptions<T>` ile okunur; koda gömülmez.
    - **Strategy / Adapter Pattern:** Dosya saklama (`LocalFileStorageService` -> ileride `CloudFileStorageService`) arayüz arkasında değiştirilebilir tutulur.
    - **Result / Guard Clause:** Derin `if-else` iç içe geçmeleri yerine erken dönüş (early return / guard clauses) tercih edilir.

---

## 3. Veritabanı Şeması ve İş Kuralları (Faz 1 / MVP)
1. **`Users`:** `Id`, `FullName`, `Phone`, `Role` (`Admin`, `Staff`, `Customer`), `PasswordHash`, `IsActive`, `CreatedAt`.
2. **`Services`:** `Id`, `Name`, `DurationMinutes`, `DefaultPrice`, `IsActive`.
3. **`StaffServices`:** `StaffId`, `ServiceId` (personel–hizmet yetkinlik eşleştirmesi).
4. **`Appointments`:** `Id`, `CustomerId`, `StaffId`, `ServiceId`, `StartTime`, `EndTime`, `Status` (`Pending`, `InProgress`, `Completed`, `Cancelled`, `NoShow`), `Notes`, `CreatedAt`.
    - Çakışma kontrolü (`HasConflictAsync`) zorunludur.
5. **`TechnicalNotes`:** `Id`, `CustomerId`, `AppointmentId` (nullable), `RecordDate`, `FormulaText`, `ExtraNotes`, `ImageRelativePath`.
6. **`Products`:** `Id`, `Name`, `SkuOrBarcode`, `SalePrice`, `StockQuantity`, `CriticalLevel`, `IsForSale`, `IsActive`.
7. **`StockMovements`:** `Id`, `ProductId`, `QuantityChange`, `MovementType` (`Purchase`, `Sale`, `SalonUsage`, `Adjustment`), `ReferenceId` (nullable), `Note`, `CreatedAt`.
8. **`Payments`:** `Id`, `AppointmentId` (nullable — randevusuz ürün satışı için), `OriginalAmount`, `DiscountAmount`, `FinalAmount`, `DiscountNote`, `PaymentMethod` (`Cash`, `Card`, `Transfer`), `PaidAt`.
    - **Esnek Fiyat:** Katalog fiyatı kasaya otomatik gelir ancak kullanıcı tarafından düzenlenebilir. Liste fiyatı ve indirim ayrı kolonlarda saklanır.

---

## 4. UI ve Responsive Kuralları (Blazor + MudBlazor)
- **Çoklu Cihaz:**
    - PC ve Tablette yan menü (`MudDrawer`) ve personel sütunlu takvim görünümü.
    - Mobilde alt navigasyon çubuğu veya kompakt menü, tek personel seçici (`MudChipSet`) takvim.
    - Dokunmatik kullanım için butonlar ve tıklama alanları geniş (`Size.Large` veya min. 44px) tutulur.
- **Localization:** Arayüzde sabit Türkçe/İngilizce string yazılmaz; tüm metinler `@L["Key"]` üzerinden `.resx` dosyalarından çekilir. Yeni bir metin eklendiğinde `AppResources.resx` (TR), `AppResources.en.resx` (EN) ve `AppResources.ru.resx` (RU) dosyalarının üçü de güncellenir.
- **Bağımlılık:** Razor bileşenleri içine doğrudan SQL veya karmaşık iş mantığı yazılmaz; sadece inject edilen servis/repository arayüzleri çağrılır.

---

## 5. Genişletilebilirlik (Faz 2'ye Hazırlık)
- Yeni özellikler eklenirken mevcut modülleri kırmamak için modüler klasör yapısı korunur.
- Veritabanı, dosya depolama ve yetkilendirme katmanları ileride:
    - Buluta geçiş (`SQLite` → `PostgreSQL / Supabase`)
    - Dışarıya açık müşteri randevu sayfası (`/randevu`)
    - WhatsApp/SMS hatırlatmaları
    - Prim hesaplama ve paket/seans takibi
      eklenebilecek şekilde gevşek bağlı (loosely coupled) tasarlanır.