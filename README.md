# YMH219 - İstemci-Sunucu Chat Uygulaması

**TcpListener / TcpClient** ile çalışan, Windows Forms arayüzlü bir istemci-sunucu sohbet sistemi.
Sunucu birden fazla istemciyi aynı "odada" toplar; istemciler kullanıcı adıyla bağlanır, herkese açık veya
özel mesaj gönderebilir. Tüm ağ işlemleri **async/await** ile yapılır; arayüz donmaz ve bağlantı hataları
uygulamayı kapatmadan kullanıcıya bildirilir.

> Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.

## Kullanılan Teknolojiler

| Teknoloji | Kullanım amacı |
|---|---|
| C# / .NET 10 | Uygulama dili ve çalışma zamanı |
| Windows Forms (`net10.0-windows`) | Sunucu ve istemci arayüzleri |
| `System.Net.Sockets` (`TcpListener`, `TcpClient`, `NetworkStream`) | TCP/IP iletişimi |
| `StreamReader` / `StreamWriter` | Satır tabanlı mesaj okuma/yazma |
| `System.Text.Json` | Mesajların tek satırlık JSON olarak serileştirilmesi |
| `async` / `await`, `CancellationToken`, `SemaphoreSlim` | Eş zamanlı bağlantılar, iptal ve güvenli yazma |

Harici NuGet paketi kullanılmamıştır.

## Proje Yapısı

```
YMH219-ChatApp/
├── ChatApp.sln
├── ChatCommon/                  → Sınıf kütüphanesi (sunucu ve istemci ortak kullanır)
│   ├── Mesaj.cs                 → Mesaj modeli + MesajTipi enum'u, JSON satırına çevirme
│   └── MesajBaglantisi.cs       → TcpClient üzerinde StreamReader/StreamWriter ile mesaj gönder/al
├── ChatServer/                  → Sunucu uygulaması
│   ├── SohbetSunucusu.cs        → TcpListener, istemci listesi, herkese/özel iletim, olaylar
│   └── SunucuForm.cs            → Port, Başlat/Durdur, bağlı istemciler listesi, günlük
└── ChatClient/                  → İstemci uygulaması
    ├── SohbetIstemcisi.cs       → Bağlan, mesaj/özel mesaj gönder, bağlantıyı kes, olaylar
    └── IstemciForm.cs           → Bağlantı bilgileri, mesaj listesi, çevrimiçi kullanıcılar
```

**İletişim protokolü:** Her mesaj tek satırlık bir JSON'dur:
`{"Tip":"Mesaj","Gonderen":"Emre","Icerik":"Merhaba","Hedef":null,"Zaman":"..."}`.
Mesaj tipleri: `Katil`, `Mesaj`, `Ozel`, `Ayril`, `Sistem`, `KullaniciListesi`, `Hata`.
Gönderen adını sunucu belirler; bir istemci başkası adına mesaj gönderemez.

## Kurulum ve Çalıştırma

1. Gereksinim: Windows, **Visual Studio 2026** (".NET masaüstü geliştirme" iş yükü) veya .NET 10 SDK.
2. Depoyu klonlayın:
   ```bash
   git clone https://github.com/EmreCansever/YMH219-ChatApp.git
   ```
3. `ChatApp.sln` dosyasını Visual Studio ile açın ve çözümü derleyin.
4. Önce **ChatServer**'ı çalıştırın (başlangıç projesi) ve **Sunucuyu Başlat**'a basın (varsayılan port: 5000).
   Windows Güvenlik Duvarı izin isterse, yalnızca aynı bilgisayarda deneyecekseniz izin vermeniz gerekmez.
5. **ChatClient**'ı bir veya birkaç kez çalıştırın
   (`ChatClient\bin\Debug\net10.0-windows\ChatClient.exe` veya Visual Studio'da *Hata Ayıkla → Yeni Örnek Başlat*).
6. İstemcide sunucu adresini (aynı bilgisayar için `127.0.0.1`, yerel ağ için sunucu penceresinde yazan IP),
   portu ve kullanıcı adını girip **Bağlan**'a basın.

Komut satırından:
```bash
dotnet run --project ChatServer
dotnet run --project ChatClient
```

## Temel Özellikler

**Sunucu**
- Belirlenen portta `TcpListener` ile dinler; her istemci ayrı bir `async` görevde işlenir.
- Bağlı istemcilerin **kullanıcı adı, IP:port, bağlanma zamanı ve mesaj sayısı** listelenir.
- Katılma/ayrılma, mesaj trafiği ve hatalar zaman damgalı **günlükte** gösterilir; günlük TXT'ye kaydedilebilir.
- Aynı kullanıcı adıyla ikinci bağlantı reddedilir.
- Durdurulduğunda istemcilere "Sunucu kapatıldı" bildirimi gönderilir.

**İstemci**
- **Bağlan / Mesaj Gönder / Bağlantıyı Kes** işlevleri; bağlantı durumu renkli çubukla gösterilir.
- Gönderilen ve alınan mesajlar **zaman bilgisiyle** ve renklerle (kendi mesajı, başkası, sistem, özel, hata) gösterilir.
- **Çevrimiçi kullanıcı listesi** sunucudan anlık gelir.
- **Özel mesaj** (isteğe bağlı geliştirme): listeden kişi seçip "Seçili kişiye özel" işaretlenir.
- **Mesaj geçmişini TXT'ye kaydetme** (isteğe bağlı geliştirme).
- Sunucu kapalıysa, adres yanlışsa veya bağlantı koparsa uygulama kapanmaz; anlaşılır bir hata mesajı gösterilir (5 sn bağlantı zaman aşımı).

## Ekran Görüntüleri

**Sunucu — bağlı istemciler ve mesaj trafiği**

![Sunucu](docs/screenshots/01-sunucu.png)

**İki istemci aynı odada mesajlaşıyor (mor satır: özel mesaj)**

![İki istemci](docs/screenshots/02-iki-istemci-mesajlasma.png)

**Sunucu kapalıyken bağlanmaya çalışınca hata bildirimi**

![Bağlantı hatası](docs/screenshots/03-baglanti-hatasi.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- İletişim şifrelenmez (düz TCP); yalnızca ders/yerel ağ ortamı içindir.
- Kimlik doğrulama yoktur; kullanıcı adı yalnızca benzersizlik açısından kontrol edilir.
- Tek bir ortak oda vardır; birden fazla oda/kanal desteği eklenebilir.
- Geliştirme fikirleri: TLS (`SslStream`), dosya gönderme, "yazıyor..." göstergesi, sunucuda mesaj geçmişini saklama.

## Öğrenci

- **Ad Soyad:** Emre Cansever
- **Öğrenci No:** 250541060
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
