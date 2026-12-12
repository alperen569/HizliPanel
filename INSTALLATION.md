# HızlıPanel Kurulum Rehberi

## Hazır paketi kurma

1. GitHub'daki [Releases](../../releases/latest) sayfasından `HizliPanel-Setup-0.1.1.exe` dosyasını indirin.
2. İndirilen dosyaya çift tıklayın. Windows SmartScreen uyarısı gösterirse, yalnızca dosyayı bu resmi proje sürüm sayfasından indirdiğinizi doğruladıysanız **Daha fazla bilgi → Yine de çalıştır** seçeneğini kullanın. Yayın paketi şu an kod imzası taşımıyor.
3. Kurulum klasörünü seçin. Kurulum yönetici yetkisi istemeden kullanıcı hesabınıza yapılır.
4. İsteğe bağlı olarak masaüstü kısayolunu ve Windows açılışında başlatmayı etkin bırakın.
5. Kurulumdan sonra HızlıPanel açılır. Arama penceresini **Alt+Space** ile çağırın.

Uygulama Windows 10 1809+ ve 64 bit Windows içindir. .NET çalışma zamanı kurulum paketine dahildir.

## Görev çubuğuna arama simgesi ekleme

Başlat menüsünde **HızlıPanel**'i bulun, sağ tıklayın ve **Görev çubuğuna sabitle**'yi seçin. Sabitlenmiş simgeye tıklamak HızlıPanel arama penceresini açar. Uygulama zaten çalışıyorsa yeni örnek açmak yerine mevcut pencereyi gösterir.

## Dosya aramasını ayarlama

HızlıPanel, Everything olmadan seçtiğiniz klasörlerde yerel indeks üzerinden arama yapabilir. Kontrol Merkezi'nde **Dosya indeksleme** bölümünü açıp klasörleri seçin ve indekslemeyi başlatın.

İsteğe bağlı olarak Everything'i voidtools'un resmi sitesinden yükleyip çalıştırabilirsiniz. HızlıPanel **Ayarlar → Everything → Yeniden kontrol et** ile bağlantıyı denetler. Everything NTFS izin penceresi gösterirse seçiminizi Everything'de yapın; HızlıPanel bu yönetici/servis ayarlarını değiştirmez. İlgili `Everything64.dll` dosyası üçüncü taraf SDK lisansı nedeniyle pakete eklenmez.

## Kaldırma ve kullanıcı verileri

Windows **Ayarlar → Uygulamalar → Yüklü uygulamalar → HızlıPanel → Kaldır** yolunu izleyin. Kullanıcı verileri `%LOCALAPPDATA%\HizliPanel` içinde kalabilir; arama geçmişi, ayarlar veya pano kayıtlarını da silmek istiyorsanız bu klasörü ayrıca kaldırın. Pano geçmişi özelliği açılırsa kopyalanan metinler yerel veritabanında düz metin olarak saklanır.
