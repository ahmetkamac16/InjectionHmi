# InjectionHmi

Plastik enjeksiyon hattı için **ISA-101** ilkelerine uygun bir operatör ekranı (HMI) prototipi.
C# / Windows Forms ile geliştirilen, açık kaynaklı bir eğitim projesidir.

> **Uyarı — sentetik veri:** Bu projedeki tüm makine, proses ve üretim verileri **sentetiktir**
> ve bir simülatör tarafından üretilir. Gerçek bir fabrika, firma, makine veya kişiye ait veri içermez.
> Proje bir eğitim çalışmasıdır; gerçek bir üretim ortamında kullanılmak üzere tasarlanmamıştır.

## Özellikler (geliştirme sürüyor)

- ISA-101 ilkelerine uygun ekran tasarımı: gri zemin, bağlamlı değer gösterimi, ekran hiyerarşisi, alarm disiplini
- Hat genel bakış ve makine detay ekranları
- Alarm yönetimi: öncelik, gecikme, histerezis ve operatör onayı
- KPI'lar: OEE, hurda oranı, çevrim süresi sapması
- Gerçek bir prosesi taklit eden veri simülatörü
- Veritabanı ile eşzamanlı çalışma: üretilen veriler anında kaydedilir, veritabanındaki değişiklikler ekrana anında yansır

## Teknolojiler

| Bileşen | Seçim |
|---|---|
| Çalışma ortamı | .NET 10 |
| Arayüz | Windows Forms (MVP deseni) |
| Veritabanı | Microsoft SQL Server (LocalDB / Express) |
| Veri erişimi | Entity Framework Core (code-first) |
| Trend grafikleri | ScottPlot.WinForms |
| Test | xUnit |

## Proje yapısı

```
InjectionHmi
├─ src/
│  ├─ InjectionHmi.Core/            Domain modelleri ve iş kuralları (dış bağımlılık yok)
│  ├─ InjectionHmi.Infrastructure/  Veritabanı erişimi, simülatör, değişiklik takibi
│  └─ InjectionHmi.WinForms/        Kullanıcı arayüzü
└─ tests/
   └─ InjectionHmi.Core.Tests/      Birim testleri
```

## Kurulum

### Gereksinimler

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio (".NET masaüstü geliştirme" iş yükü) veya başka bir .NET IDE
- SQL Server Express LocalDB
- EF Core komut satırı aracı:

  ```bash
  dotnet tool install --global dotnet-ef
  ```

### Çalıştırma

```bash
git clone <depo-adresi>
cd InjectionHmi
dotnet ef database update -p src/InjectionHmi.Infrastructure -s src/InjectionHmi.WinForms
dotnet run --project src/InjectionHmi.WinForms
```

Varsayılan bağlantı cümlesi Windows kimlik doğrulamalı LocalDB kullanır ve parola içermez.
Farklı bir SQL Server kullanacaksanız bağlantı cümlesini `dotnet user-secrets` ile tanımlayın;
parola içeren bağlantı bilgilerini depoya eklemeyin.

## Katkı

- Kod, veritabanı ve commit mesajlarında İngilizce; yorum satırlarında Türkçe kullanılabilir.
- Commit mesajları [Conventional Commits](https://www.conventionalcommits.org/) biçimindedir
  (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`, `chore:`).
- Depoya parola, anahtar, kişisel veri veya gerçek firma bilgisi eklenmez.

## Lisans

[MIT](LICENSE)
