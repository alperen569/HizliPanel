# HızlıPanel

Windows görev çubuğundan veya **Alt+Space** kısayoluyla açılan hafif bir arama başlatıcısı. Uygulamalar, dosyalar, klasörler, hesaplamalar, notlar, komutlar ve web araması tek pencerede.

## Kurulum

1. [Son sürümün indirme sayfasını](../../releases/latest) açın.
2. `HizliPanel-Setup-0.1.1.exe` dosyasını indirip çalıştırın.
3. Kurulum tamamlanınca HızlıPanel'i açın. İsterseniz kurulumda masaüstü kısayolu ve Windows açılışında başlatma seçeneklerini etkin bırakın.
4. Görev çubuğunda kalıcı arama simgesi için Başlat menüsünde **HızlıPanel**'i bulun, sağ tıklayın ve **Görev çubuğuna sabitle**'yi seçin.

Kurulum paketi uygulamayı kendi .NET çalışma zamanı ile getirir; ayrıca .NET yüklemek gerekmez. Windows 10 1809 veya daha yeni bir sürümün 64 bit edisyonu gerekir. Uygulama imzalı değildir; Windows SmartScreen indirme uyarısı gösterebilir.

## Kullanım

- **Alt+Space** ile arama penceresini açın. Kısayolu Ayarlar'dan değiştirebilirsiniz.
- Başlat menüsündeki veya görev çubuğuna sabitlenmiş HızlıPanel simgesine tıklayarak da açabilirsiniz.
- Ayarlar'dan renk temasını, arka plan rengini ve görselini seçin; görsel/tema karışımını saydamlık kaydırıcısıyla ayarlayın.
- Dosya araması için Kontrol Merkezi'nden yerel indekslenecek klasörleri seçebilirsiniz.

### Everything ile hızlı dosya araması (isteğe bağlı)

HızlıPanel Everything olmadan da çalışır; bu durumda seçtiğiniz klasörlerin yerel indeksi kullanılır. Daha hızlı sistem genelinde arama için:

1. Everything'i [voidtools.com](https://www.voidtools.com/) adresinden indirip kurun ve çalıştırın.
2. HızlıPanel'in **Ayarlar → Everything** bölümünden **Yeniden kontrol et**'e basın.
3. NTFS dizinlerini indekslemek için Everything'in istediği seçeneği kendi tercihlerinize göre belirleyin. Servis kullanmadan çalıştırmak veya NTFS indekslemeyi kapatmak da mümkündür; bu seçim HızlıPanel tarafından değiştirilmez.

`Everything64.dll` Everything SDK'sına aittir ve bu depoya veya kurulum paketine eklenmez. İsteğe bağlı entegrasyonu kullanacaksanız SDK'yı voidtools'un resmi indirme sayfasından edinin ve lisans koşullarını inceleyin. DLL olmadan da uygulamanın yerel indeks araması çalışır.

## Kaynaktan derleme

Gereksinimler: Windows, .NET 9 SDK, x64 derleme araçları. İsteğe bağlı kurulum paketi için Inno Setup 7.

```powershell
dotnet build .\HizliPanel.sln -c Release
dotnet publish .\HizliPanel\HizliPanel.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=false -p:DebugType=none -o .\publish\win-x64
```

Tek dosyalık uygulama `publish\win-x64\HizliPanel.exe` konumunda oluşur. Kurulum paketini üretmek için önce `publish.bat` dosyasını çalıştırın, sonra `İnstaller\HizliPanel.iss` dosyasını Inno Setup Compiler ile derleyin. Çıktı `publish\HizliPanel-Setup-0.1.1.exe` olur.

## Veri ve gizlilik

Ayarlar, arama geçmişi ve isteğe bağlı pano geçmişi `%LOCALAPPDATA%\HizliPanel` altında saklanır. Pano geçmişi varsayılan olarak kapalıdır; açıldığında kopyalanan metinler yerel veritabanına düz metin olarak yazılır. Arama metinleri ağ üzerinden yalnızca kullanıcı web aramasını seçtiğinde varsayılan tarayıcıya gönderilir.

## Sorun giderme

- Kısayol açılmıyorsa başka bir uygulamanın aynı kısayolu kullanıp kullanmadığını kontrol edin; HızlıPanel ayarlarından farklı bir kombinasyon seçin.
- Everything bağlı değilse HızlıPanel yerel dosya aramasına döner. Everything'i yeniden başlatıp ayarlardaki kontrolü tekrar deneyin.
- Günlük dosyası `%LOCALAPPDATA%\HizliPanel\log.txt` konumundadır. Sorun raporlarında kişisel dosya yollarınızı paylaşmadan önce günlüğü inceleyin.

## Sürüm

v0.1.1 — ilk herkese açık paketleme sürümü.
