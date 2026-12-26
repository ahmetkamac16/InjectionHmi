# CLAUDE.md

Bu dosya, bu depoda çalışan Claude (ve diğer yapay zekâ asistanları) için proje kurallarını tanımlar.
Buradaki kurallar, kullanıcının sohbette açıkça verdiği talimatlar dışında her zaman geçerlidir.

---

## 1. Proje özeti

- **Proje:** Plastik enjeksiyon hattı için ISA-101 ilkelerine uygun HMI (operatör ekranı) prototipi. Açık kaynak olarak geliştiriliyor.
- **Teknoloji:** .NET 10 (LTS), Windows Forms, MVP deseni, Microsoft.Extensions.Hosting / DI,
  EF Core (code-first), MSSQL (LocalDB / Express), ScottPlot.WinForms, xUnit.
- **Veri:** Tüm veriler **sentetiktir**. Gerçek bir makine, fabrika veya firma verisi kullanılmaz.

---

## 2. Çalışma şekli

- Proje **adım adım** ve kullanıcıyla birlikte ilerler. Kullanıcının istediği adımı yap; bir sonraki adıma kullanıcı onay vermeden geçme.
- Her adımda önce ne yapacağını kısaca söyle, sonra uygula. İş bitince neyin değiştiğini özetle.
- Belirsiz bir konuda tahmin yürütme, sor.
- **Önce sorulması gerekenler:**
  - Yeni bir NuGet paketi eklemek
  - Veritabanı şemasını değiştirmek veya yeni migration oluşturmak
  - Bu dosyadaki mimari kurallardan, mevcut tablo yapısından veya ekran hiyerarşisinden sapmak
  - Dosya silmek ya da toplu yeniden adlandırma yapmak
- **Veri girişi:** Veritabanına seed / örnek veri **yalnızca kullanıcı istediğinde** ve kullanıcının verdiği içerikle eklenir. Kendiliğinden veri uydurup ekleme.

---

## 3. Git ve GitHub kuralları (KESİN)

- **Kullanıcı açıkça söylemeden `git commit` YAPMA.**
- **Kullanıcı açıkça söylemeden `git push` YAPMA.**
- Bir commit onayı yalnızca o commit için geçerlidir; sonraki commit'ler için tekrar onay gerekir.
- Kullanıcıya sormadan şunları da yapma:
  - `git push --force`, `git rebase`, `git reset --hard`, geçmişi değiştiren her işlem
  - Branch silme, remote ekleme/değiştirme
  - Tag veya GitHub release oluşturma
  - Pull request, issue veya yorum açma
- Commit'e hazır olunduğunda şu sırayla ilerle:
  1. `git status` ve değişikliklerin kısa özetini göster.
  2. Gizlilik kontrolünü yap (Bölüm 8).
  3. Bir commit mesajı **öner** ve kullanıcının onayını bekle.
- **Commit mesajları İngilizce** ve [Conventional Commits](https://www.conventionalcommits.org/) biçiminde yazılır:
  - `feat: add alarm acknowledgement to alarm summary screen`
  - `fix: correct OEE availability when machine is in setup`
  - `refactor:`, `test:`, `docs:`, `chore:`, `build:`
- Commit'ler küçük ve tek amaçlı olmalı. Derlenmeyen veya testleri kırılan kod commit'e önerilmez.
- Branch yapısı: `main` her zaman derlenebilir durumda tutulur. Yeni işler `feature/<kisa-ad>` veya `fix/<kisa-ad>` dallarında yapılır (kullanıcı aksini söylemezse).

---

## 4. Dil ve isimlendirme kuralları

| Alan | Dil |
|---|---|
| Sınıf, metot, değişken, property, enum, namespace, dosya ve klasör adları | **İngilizce** |
| Veritabanı tablo, kolon, index, constraint adları | **İngilizce** |
| Migration adları, test adları, config anahtarları | **İngilizce** |
| Commit mesajları | **İngilizce** |
| Kod içi yorum satırları ve XML doc yorumları | Türkçe olabilir |
| Kullanıcı arayüzündeki metinler (etiket, buton, alarm metni) | Türkçe |
| `docs/` altındaki dokümanlar | Türkçe |

- Türkçe karakterler (ç, ğ, ı, ö, ş, ü) **hiçbir tanımlayıcıda** kullanılmaz.
- Kısaltma kullanma: `cushionMm`, `moldTemperature`, `alarmDefinition`; `cshn`, `mt`, `ad` değil.
- Arayüz metinleri kod içine dağıtılmaz; tek bir kaynakta toplanır (`Resources` veya `UiText` sınıfı).

### İsimlendirme kuralları (C#)

| Öğe | Kural | Örnek |
|---|---|---|
| Sınıf, struct, record, enum, delegate | `PascalCase` | `AlarmDefinition`, `MachineState` |
| Interface | `I` öneki + `PascalCase` | `IMachineRepository`, `ITagSource` |
| Metot, property, event, namespace | `PascalCase` | `AcknowledgeAlarm()`, `CycleTime` |
| Async metot | `Async` sonekiyle | `GetActiveAlarmsAsync()` |
| Sabit (`const`) | `PascalCase` | `DefaultRefreshIntervalMs` |
| Private / private protected alan | `_camelCase` | `_tagRepository` |
| Parametre ve yerel değişken | `camelCase` | `machineId`, `moldTemperature` |
| Enum üyeleri | `PascalCase`, tekil enum adı | `MachineState.Running` |
| Boolean | `Is`, `Has`, `Can` önekiyle | `IsScrap`, `HasActiveAlarm` |
| Generic tip parametresi | `T` öneki | `TEntity`, `TResult` |

### Kod biçimi

- **Kodlama:** UTF-8. **Satır sonu:** CRLF (Windows). Git tarafında `core.autocrlf=true` kullanılır.
- **Girinti:** 4 boşluk (sekme yok). `.json`, `.xml`, `.csproj`, `.props`, `.yml` dosyalarında 2 boşluk.
- Her dosya tek bir boş satırla biter; satır sonlarında boşluk bırakılmaz.
- **File-scoped namespace** kullanılır: `namespace InjectionHmi.Core.Alarms;`
- `using` yönergeleri namespace'in dışında, dosyanın en üstünde; `System` ile başlayanlar önce gelir. Kullanılmayan `using` bırakılmaz.
- Her dosyada tek bir public tip bulunur; dosya adı tip adıyla aynıdır.
- `if`, `else`, `for`, `foreach`, `while` bloklarında süslü parantez **her zaman** kullanılır (tek satır olsa bile). Açılış süslü parantezi yeni satırda (Allman stili).
- Erişim belirleyicileri (`public`, `private`, `internal`) **her zaman** açıkça yazılır.
- Değişmeyen alanlar `readonly` olarak işaretlenir.
- `var`: tip sağ tarafta açıkça görünüyorsa kullanılır (`var machine = new Machine(...)`); yerleşik tiplerde ve tipin belirsiz olduğu yerlerde açık tip yazılır (`int count = ...`).
- Uygun yerlerde primary constructor kullanılır (özellikle bağımlılık enjeksiyonu alan servislerde).
- Tek satırlık metot ve property'lerde expression-bodied (`=>`) yazım tercih edilir; çok satırlı mantıkta blok gövde kullanılır.
- Bir satır 120 karakteri geçmez.
- Otomatik üretilen dosyalar (`Migrations/*.cs`, `*.Designer.cs`) elle düzenlenmez ve stil kurallarının dışında tutulur.
  İstisna: EF'in üretemediği SQL'i (örn. Change Tracking) içeren migration'lar boş oluşturulur ve yalnızca `Up`/`Down` gövdesi elle yazılır.

---

## 5. Mimari kurallar

Solution yapısı:

```
InjectionHmi.slnx
├─ Directory.Build.props            Tüm projelere ortak derleme ayarları
├─ Directory.Packages.props         Tüm NuGet paket sürümleri (merkezi yönetim)
├─ src/
│  ├─ InjectionHmi.Core/            Domain modelleri, arayüzler (ITagSource, repository'ler),
│  │                                TagCache, AlarmEngine, KpiService
│  ├─ InjectionHmi.Infrastructure/  HmiDbContext, EF Core konfigürasyonları, migration'lar,
│  │                                yazma servisleri, eşzamanlama (Change Tracking), simülatör
│  ├─ InjectionHmi.WinForms/        MainForm, ekranlar, özel kontroller, Theme, Presenter'lar
│  └─ InjectionHmi.SimServer/       (bonus) OPC UA simülasyon sunucusu
├─ docs/
└─ tests/
   ├─ InjectionHmi.Core.Tests            Domain testleri (veritabanı yok)
   └─ InjectionHmi.Infrastructure.Tests  Veritabanı entegrasyon testleri (LocalDB)
```

- Paket sürümleri **yalnızca** `Directory.Packages.props` içinde tanımlanır; `.csproj` dosyalarındaki `PackageReference` öğelerinde `Version` yazılmaz.
- Tüm projelere ortak ayarlar (hedef çatı, Nullable, TreatWarningsAsErrors) `Directory.Build.props` içindedir; projelerde tekrar edilmez.

**Clean Architecture bağımlılık kuralı:**

- Bağımlılıklar **her zaman içe doğrudur**: `WinForms → Core`, `Infrastructure → Core`.
- `Core` hiçbir projeye ve dış kütüphaneye (EF Core, WinForms, SqlClient) bağımlı **değildir**.
- `Core` içinde EF Core attribute'ları (`[Key]`, `[Table]` vb.) kullanılmaz. Tablo ayarları `Infrastructure` içinde `IEntityTypeConfiguration<T>` (Fluent API) ile yapılır.
- `WinForms`, `DbContext`'i doğrudan kullanmaz; Core'daki arayüzler üzerinden çalışır.
- `WinForms` projesinin `Infrastructure`'a referansı **yalnızca** `Program.cs`'teki DI kaydı içindir (`services.AddInfrastructure(...)`).
- Form ve UserControl'ler yalnızca gösterir ve olay iletir; mantık Presenter'larda ve Core servislerinde durur (MVP).
- Ekranlar veritabanını doğrudan okumaz; `IHmiStateStore` üzerinden yayınlanan `HmiSnapshot`'ı gösterir.
  İstisnalar presenter aracılığıyla okunan geçmiş ve hesaplanmış verilerdir: trendler (`ITagHistoryReader`),
  vardiya OEE'si (`IShiftKpiReader`), iş emri/duruş bilgisi (`IProductionStatusReader`) ve duruş sebepleri
  (`IDowntimeReasonReader`).
- Her ekran `Screens/` altında `IHmiScreen` uygulayan bir `UserControl`'dür; gezinme `MainForm` içindedir.
  Ekran mantığı (veri yükleme, alarm onayı) `Presenters/` altındaki sınıflardadır.
- ScottPlot yalnızca `Controls/TrendChart` içinde kullanılır.
  `SnapshotChanged` olayı arka plan thread'inden gelir, kontroller `BeginInvoke` ile UI thread'inde güncellenir.

---

## 6. Veri ve senkronizasyon kuralları

- **Code-first:** Şema C# entity'lerinden ve migration'lardan üretilir. Veritabanında elle şema değişikliği yapılmaz.
- **Veritabanı tek doğruluk kaynağıdır (single source of truth).** Program ile veritabanı eşzamanlı çalışır:
  - **Program → DB:** Simülatörün ürettiği değerler ve operatör işlemleri (alarm onayı vb.) oluştukları anda, transaction içinde yazılır. Saniyeler süren toplu yazma (batching) kullanılmaz.
  - **DB → Program:** Ekranlar değerleri veritabanından okur (500 ms – 1 sn aralıkla tek sorgu). Ekranda gösterilen her değer veritabanındaki değerle aynıdır.
  - **DB'de dışarıdan yapılan değişiklikler** (SSMS'den veri girişi, limit değişikliği): SQL Server **Change Tracking** ile algılanır; yalnızca değişen tablolar yeniden yüklenir.
- Proses verisini yalnızca simülatör (`Infrastructure/Simulation`) üretir ve yazma servisleri üzerinden yazar.
  Simülatör `appsettings.json` içindeki `Simulation:Enabled` ile kapatılabilir; o durumda veriler yalnızca veritabanından gelir.
  İlk açılışta son `Simulation:BackfillHours` saatin çevrim, durum ve trend verisi üretilir
  (yalnızca o aralıkta hiç çevrim yoksa). Uygulama kapanırken makineler `Unknown` durumuna alınır.
- Vardiyalar `Shifts` tablosundadır ve tesis saatine (`Plant:TimeZone`) göre tanımlıdır; gece yarısını geçebilir.
  OEE = Kullanılabilirlik × Performans × Kalite, Core'daki `OeeCalculator` ile hesaplanır; formül başka yerde tekrarlanmaz.
  Planlı süre = vardiyanın geçen kısmı − planlı sebepli duruşlar (mola, planlı bakım, kalıp değişimi).
- Duruş kayıtları makine durum değişikliğiyle açılır ve kapanır (Beklemede/Ayar/Arıza → açık, Çalışıyor/Bilinmiyor → kapalı);
  bunu yalnızca `ProductionRecorder` (ve aynı kuralla geriye dönük veri üretimi) yapar. Duruş sebebi `IDowntimeService` ile atanır.
- Çevrimler aktif iş emrine bağlanır; iş emri geçişleri (tamamlama, sıradakini başlatma) Core'daki `WorkOrderFlow` ile yapılır.
  Simülasyonda iş emirlerini `WorkOrderPlanner` üretir; gerçek bir tesiste bu iş planlama sisteminindir.
- Manuel hurda yalnızca `IScrapEntryService` ile girilir: makinenin iyi saydığı parçayı hurdaya çevirir
  (iş emrinde iyi adet azalır, hurda artar; vardiya OEE'sinde toplam aynı kalır, kalite düşer).
- Giriş zorunludur. Kullanıcılar `Users` tablosundadır; operatörler bir makineye atanır ve PIN ile, diğer roller
  parola ile girer. PIN/parola yalnızca PBKDF2 hash'i (tuzlu) olarak saklanır; düz metin loglanmaz, kaydedilmez.
- Repoda varsayılan kullanıcı, PIN ya da parola bulunmaz. İlk yönetici uygulamanın ilk açılışında oluşturulur;
  demo kullanıcılarının PIN/parolasını o an yönetici girer. Testlerde yalnızca testlere özel kurgu değerler kullanılır.
- Yetki kontrolü rol adına değil `Permission` üzerinden yapılır; rol–yetki eşleşmesi yalnızca `RolePermissions`
  içindedir. Komut çalıştıran presenter'lar yetkiyi kendisi de kontrol eder (menüyü gizlemek yeterli sayılmaz).
- Kayıtlara (alarm onayı, duruş sebebi, hurda) giriş yapmış kullanıcının kullanıcı adı yazılır (`UserSessionContext`).
- Operatör istasyonu (`OperatorStationScreen`) makinenin başındaki terminaldir; genel bakış ve makine detayı vardiya
  amiri tarafındadır. İstasyondaki büyük yazı tipleri ve seçili düğme renkleri de `HmiTheme` içindedir.
- Anlık değerler `TagCurrentValues` tablosunda (tag başına tek satır, güncellenir), geçmiş değerler `TagHistory` tablosunda (yalnızca ekleme) tutulur.
- Her proses değeri **değer + zaman damgası + kalite** (`Value`, `SourceTimestamp`, `Quality`) ile taşınır ve saklanır.
- Tarih/saat değerleri UTC olarak saklanır, arayüzde yerel saate çevrilir. `DateTime.Now` yerine `IClock` soyutlaması kullanılır.
- Limitler, hedefler, gecikmeler ve alarm eşikleri koda gömülmez; veritabanındaki tanımlardan okunur.
- Sorgularda `AsNoTracking()` okuma için, değişiklik için ayrı ve kısa ömürlü `DbContext` kullanılır (`IDbContextFactory`).
- **Yıkıcı işlemler** (`DROP`, `TRUNCATE`, `WHERE`'siz `DELETE/UPDATE`, `database drop`, veri kaybettiren migration) kullanıcı onayı olmadan çalıştırılmaz.

---

## 7. Kod kalitesi (clean code)

- SOLID ilkeleri; her sınıfın tek sorumluluğu olur.
- Küçük metotlar, erken dönüş (guard clause), derin iç içe `if` yok.
- Sihirli sayı yok; adlandırılmış sabitler veya veritabanı tanımları kullanılır.
- Value object'ler `record`; entity'lerin durumu yalnızca kendi metotlarıyla değişir (public setter yok).
- İş kuralı ihlalleri için exception yerine `Result` tipi; exception yalnızca beklenmeyen durumlar için.
- I/O yapan her metot `async`'tir ve `CancellationToken` alır. `.Result` / `.Wait()` kullanılmaz.
- Arayüz güncellemeleri UI thread'inde yapılır; arka plan thread'lerinden kontrollere doğrudan erişilmez.
- `Nullable` açık, uyarılar hata olarak ele alınır (`TreatWarningsAsErrors`).
- Kullanılmayan kod, yorum satırına alınmış eski kod ve `TODO` bırakılmaz (gerekirse kullanıcıya not olarak söylenir).
- Alarm motoru ve KPI hesapları için birim testleri yazılır; testler veritabanı olmadan çalışır.
- `tests/InjectionHmi.Core.Tests/Architecture` altındaki mimari testleri bağımlılık kuralını korur; bu testler kırılırsa kural ihlal edilmiştir, test değiştirilmez.

---

## 8. Gizlilik ve güvenlik (açık kaynak)

Bu depo herkese açıktır. Depoya giren her şey herkes tarafından görülebilir ve git geçmişinden silinmesi zordur.

- **Gizli bilgi commit'lenmez:** parola, bağlantı cümlesindeki kullanıcı adı/parola, API anahtarı, token, sertifika (`.pfx`, `.pem`), `.env` dosyaları.
  - Geliştirme bağlantı cümlesi yalnızca Windows kimlik doğrulamalı LocalDB olabilir (`Trusted_Connection=True`, parola içermez).
  - Parola gerektiren bağlantılar için `dotnet user-secrets` veya ortam değişkeni kullanılır.
  - `appsettings.Development.json`, `appsettings.Local.json`, `*.user`, `secrets.json` `.gitignore`'da olmalıdır.
- **Kişisel veri commit'lenmez:** gerçek kişi adları, öğrenci numaraları, e-posta, telefon. Operatör ve kullanıcı adları sentetik olmalıdır (`Operator01`, `Technician01`).
- **Ders materyali commit'lenmez:** ders slaytları, sınıf fotoğrafları, hocanın adı veya notları, ödev yönergesinin birebir kopyası. `docs/` altında yalnızca projenin kendi dokümanları bulunur.
- **Gerçek firma bilgisi kullanılmaz:** gerçek firma, müşteri, makine üreticisi markası, kalıp veya parça numarası. Tüm isimler kurgusaldır.
- Sentetik verilerin gerçek olmadığı README'de açıkça belirtilir.
- Loglara kişisel veri veya bağlantı cümlesi yazılmaz.
- **Her commit önerisinden önce** değişiklikler gizli bilgi ve kişisel veri açısından kontrol edilir; şüpheli bir şey varsa commit önerilmez, kullanıcıya bildirilir.
- Kullanıcı sohbete parola veya anahtar yapıştırırsa bunu dosyaya yazma, tekrar etme; kullanıcıyı uyar.
- Yanlışlıkla gizli bilgi commit'lendiyse kullanıcıya hemen bildir; geçmişi kendiliğinden değiştirmeye çalışma.

---

## 9. ISA-101 arayüz kuralları

- Gri zemin, az renk. Renk yalnızca anormal durum ve alarm için kullanılır; renk tek ipucu değildir (ikon / şekil / metin eşlik eder).
- Sayı yerine bağlam: değerler hedef ve sınırlarla birlikte gösterilir (örn. `61,8 °C (55–65)`).
- Ekran hiyerarşisi: Hat genel bakış → Makine detayı → Tanı/trend; her ekrandan alarm özetine erişim.
- Alarm disiplini: her alarmın koşulu, önceliği ve operatör aksiyonu tanımlıdır; gecikme ve histerezis ile tekrarlayan alarmlar engellenir.
- Alarmları yalnızca alarm motoru oluşturur ve temizler (`Core/Alarms/AlarmEvaluator` kararı verir,
  `Infrastructure/Alarms/AlarmMonitor` yazar). Operatör yalnızca onaylar. Güvenilmeyen (kalitesi Good olmayan)
  veriyle alarm oluşturulmaz veya temizlenmez; bir tanım için aynı anda yalnızca bir aktif alarm olur.
- Kalitesi `Bad` / `Uncertain` olan değerler soluk ve `?` işaretiyle gösterilir.
- Renk paleti, yazı tipleri, boşluklar ve köşe yarıçapı yalnızca `HmiTheme` sınıfından alınır; formlarda ve
  kontrollerde sabit renk kodu ya da ölçü yazılmaz.
- Görsel dil kart tabanlıdır: içeriğini kendisi çizen kontroller `CardControl`'den türer, başka kontrolleri
  gruplayan alanlar `CardPanel` kullanır. Kart içinde kart kullanılmaz (iç kontrolde `ShowCard = false`).
  Düğmeler `HmiButton`; ortak çizimler (kart, ilerleme çubuğu, makine durum simgesi) `HmiDrawing` içindedir.
- Sayılar `ValueFormatter` ile Türkçe biçimde gösterilir (ondalık ayırıcı virgül).
- Sınır dışı ama alarm olmayan değerler `HmiTheme.Abnormal` (mor) ile; alarmlar öncelik rengi **ve** şekliyle
  (Yüksek: kare "1", Orta: üçgen "2", Düşük: ters üçgen "3") gösterilir.
- Kontrol tag adlarını `LineTagNames` sabitlerinden alır; tag adı metin olarak yazılmaz.

---

## 10. Sık kullanılan komutlar

```bash
# Derleme ve test
dotnet build
dotnet test

# Migration (Infrastructure projesinde, başlangıç projesi WinForms)
dotnet ef migrations add <MigrationName> -p src/InjectionHmi.Infrastructure -s src/InjectionHmi.WinForms -o Persistence/Migrations
dotnet ef database update -p src/InjectionHmi.Infrastructure -s src/InjectionHmi.WinForms

# Uygulamayı çalıştırma
dotnet run --project src/InjectionHmi.WinForms
```

`InjectionHmi.Infrastructure.Tests`, LocalDB üzerinde ayrı bir `InjectionHmi_Test` veritabanı kullanır;
her test çalıştırmasında bu veritabanı silinip yeniden oluşturulur. Uygulamanın `InjectionHmi`
veritabanına dokunmaz. Testler başka bir sunucuda çalışacaksa `INJECTIONHMI_TEST_CONNECTION`
ortam değişkeni tanımlanır.

`dotnet ef database update` veri kaybına yol açabilecek bir migration içeriyorsa önce kullanıcıya sor.

---

## 11. Bir işin "bitti" sayılması için

- Kod derleniyor, uyarı yok.
- İlgili testler yazıldı ve geçiyor.
- İsimlendirme ve mimari kurallarına uyuluyor.
- Gizlilik kontrolü yapıldı.
- Kullanıcıya değişikliklerin özeti ve (istenirse) önerilen commit mesajı sunuldu. **Commit ve push yalnızca kullanıcı söylediğinde.**
