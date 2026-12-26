# Hastane Otomasyon Sistemi

ASP.NET Core 8, Entity Framework Core ve PostgreSQL ile katmanlı mimaride geliştirilmiş hastane yönetim uygulaması.

## Neler yapılabiliyor?

| Bölüm | İşlemler | Kim kullanır? |
|---|---|---|
| Hastalar | Kayıt, arama, düzenleme, geçmişi görme | Tüm personel görür; resepsiyon, hemşire ve yönetici kaydeder |
| Randevular | Doktorun boş saatlerinden randevu verme, değiştirme, iptal | Resepsiyon, hemşire, yönetici |
| Doktorlar | Çalışma saatleri, izin isteme ve onaylama | Yönetici; doktor kendi iznini ister |
| Muayeneler | Şikâyet, tanı, tedavi ve kontrol tarihi | Randevunun doktoru |
| Reçeteler ve ilaçlar | Reçete yazma, teslim, stok takibi | Doktor yazar; hemşire veya yönetici teslim eder |
| Laboratuvar | Test isteme, sonuç girme, onaylama | Doktor ister ve onaylar; laboratuvar teknisyeni sonuç girer |
| Faturalar | Kalem, indirim, vergi, ödeme, gelir raporu | Resepsiyon, yönetici |
| Kullanıcılar ve tanımlar | Hesaplar, görevler, departmanlar | Yönetici |

Korunan kurallar: aynı saate iki randevu verilemez, stoktan fazla ilaç teslim edilemez, kalan borçtan fazla ödeme
alınamaz, onaylanmış test sonucu değiştirilemez. Hasta, fatura ve test kayıtları silinmez; pasife alınır veya iptal edilir.

## Kurulum

1. .NET 8 SDK ve PostgreSQL kurun.
2. `HospitalManagementSystem_SourceCode/src/HospitalManagement.Web` klasöründeki `appsettings.Local.example.json`
   dosyasını `appsettings.Local.json` adıyla kopyalayın; veritabanı parolasını ve ilk yöneticinin parolasını yazın.
   Bu dosya git'e eklenmez.
3. Çalıştırın:

```bash
cd HospitalManagementSystem_SourceCode/src
dotnet run --project HospitalManagement.Web
```

Uygulama http://localhost:5000 adresinde açılır. Veritabanı, görevler ve yönetici hesabı ilk çalıştırmada oluşur.

`SeedDemoData` değeri `true` ise uydurma hastalar, randevular ve şu hesaplar da eklenir: `doktor1`, `doktor2`, `hemsire`,
`resepsiyon`, `laborant`. Hepsinin parolası yöneticininkiyle aynıdır; gerçek kullanımda bu ayarı `false` yapın.

Tablolar şu an doğrudan modelden oluşturulur. Modeli sonradan değiştirecekseniz önce migration ekleyin;
uygulama migration bulduğunda açılışta onu uygular:

```bash
dotnet ef migrations add IlkSurum --project HospitalManagement.DataAccess --startup-project HospitalManagement.Web
```

## Testler

Testler gerçek bir PostgreSQL üzerinde uçtan uca çalışır. Bağlantı bilgisi `HOSPITAL_TEST_DB` ortam değişkeninden okunur;
bu veritabanı her çalıştırmada silinip yeniden oluşturulur.

```bash
dotnet test HospitalManagement.sln
```

GitHub Actions her gönderimde projeyi derler ve testleri çalıştırır.

## Yapı

| Klasör | Görev |
|---|---|
| `HospitalManagement.Domain` | Varlık sınıfları |
| `HospitalManagement.DataAccess` | EF Core, repository ve Unit of Work |
| `HospitalManagement.Business` | İş kuralları ve servisler |
| `HospitalManagement.Web` | ASP.NET Core MVC, giriş ve yetkilendirme |
| `HospitalManagement.Tests` | Uçtan uca testler |

Tasarım belgeleri [`docs`](HospitalManagementSystem_SourceCode/docs) klasöründedir.

## Bilinen sınırlar

- Bildirim ve işlem günlüğü tabloları var, ekranları henüz yok.
- Bu bir öğrenme projesidir. Gerçek hasta verisiyle kullanılmadan önce güvenlik ve KVKK açısından denetlenmelidir.

## İletişim

Muhammet İslam Demir · [LinkedIn](https://www.linkedin.com/in/mislamdemir44/) · [GitHub](https://github.com/Mislamdemir44)
