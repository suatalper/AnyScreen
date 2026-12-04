# AnyScreen — hedef mimari

## Mevcut prototipin kod sınırları

| Sorumluluk | Kod | Sonraki aşamada değişecek parça |
| --- | --- | --- |
| Kare kaynağı | `Capture/IFrameSource.cs`, `DesktopFrameSource.cs` | Sanal monitör kareleri için ikinci kaynak |
| Kareyi sıkıştırma | `Encoding/JpegFrameEncoder.cs`, `Streaming/H264StreamService.cs` (FFmpeg) | Yerel Media Foundation kodlayıcısı veya donanım kodlayıcı |
| Ağ yayını | `Streaming/MjpegStreamService.cs`, `H264StreamService.cs` | Gecikme ve güvenlik ölçümlerine göre iletim |
| Sunucu ve oturum bağlantısı | `Program.cs`, `HostOptions.cs` | Eşleştirme arayüzü ve cihaz yönetimi |

`IFrameSource.CaptureFrame()` bir `Bitmap` döndürür; çağıran taraf her kareyi kullanımdan sonra serbest bırakır. Bu, prototipin basit arayüzüdür. IddCx swapchain yüzeylerini sonraki aşamada buraya kopyalamadan bağlayabilmek için kare temsili yeniden değerlendirilecektir.

> Uygulama notu (4 Aralık 2026): JPEG tarayıcı prototipi ve isteğe bağlı FFmpeg H.264 / Kotlin MediaCodec denemesi kodlandı. H.264 yolu ve Android istemcisi henüz derlenip gerçek cihazda doğrulanmadı. IddCx sürücüsü henüz yok.

> Durum: Windows JPEG göndericisi derlenip ekran yakalama kontrolünden geçti; H.264 gönderici ve Android alıcı kaynak kodu hazır ama uçtan uca doğrulanmadı.

## Ürün davranışı

| Mod | Kullanıcıya görünen sonuç | Windows tarafındaki kaynak |
| --- | --- | --- |
| Ekranı yansıt | Bilgisayardaki seçili ekran Android'de de görünür | Mevcut ekranın görüntüsünü yakala |
| Ekranı genişlet | Android ayrı bir Windows monitörü olarak görünür; pencereler iki ekran arasında taşınır | Sanal monitör sürücüsünün sağladığı yeni ekranın kareleri |

Bilgisayarın kendi ekranı her iki modda da açık kalır. İlk sürüm aynı ağda tek Android cihazı ve tek görüntü akışını hedefler. İnternet üzerinden erişim, ses, dokunmatik/kalem girişi, USB bağlantısı, iOS/macOS ve birden çok alıcı sonraki aşamalardır.

## Bileşenler ve veri akışı

```mermaid
flowchart LR
    UI["Windows arayüzü / oturum yönetimi"] --> HOST["Görüntü ana makinesi"]
    MIRROR["Mevcut ekran yakalama"] --> HOST
    IDD["Sanal monitör sürücüsü"] --> HOST
    HOST --> NET["Yerel ağ / H.264 akışı"]
    NET --> ANDROID["Android çözücü / görüntü"]
```

- **Windows arayüzü (C#/.NET):** cihaz eşleştirme, mod seçimi, çözünürlük/kare hızı ayarı ve bağlantı durumu. Arayüz kare işlemez.
- **Yansıtma kaynağı (Windows.Graphics.Capture):** kullanıcının seçtiği mevcut ekranı yakalar. Bu API tek başına yeni monitör yaratmaz.
- **Genişletme kaynağı (C++/UMDF + IddCx):** Windows'a sanal monitör tanıtır ve o monitörün swapchain karelerini alır. Sürücü yalnızca monitör/kare sorumluluğunu taşır; oturum ve ağ mantığı kullanıcı uygulamasındadır. Sürücü ile kullanıcı uygulaması arasındaki IPC/kare aktarımı prototipte ölçülerek seçilecek.
- **Kodlama ve ağ (Windows yerel bileşeni):** kareleri H.264'e kodlar, yerel ağda Android istemciye gönderir. Deneysel ilk aktarım için TCP, gecikme testi sonrası gerekirse UDP tabanlı akış değerlendirilir. Sürüm, oturum, çözünürlük, zaman damgası ve anahtar kare isteği kontrol mesajları ile görüntü verisi ayrı tutulur.
- **Android (Kotlin):** bilgisayara bağlanır, H.264 akışını MediaCodec ile Surface üzerinde çözer; kopma/yeniden bağlanma durumlarını gösterir.

## İnşa sırası ve kabul koşulları

1. **Yansıtma prototipi:** Windows ekranından Android'e aynı ağda canlı görüntü. Bağlantı kopup geldiğinde uygulama yeniden bağlanabilir. Bu aşama uçtan uca yakalama, kodlama, ağ ve çözme hattını kanıtlar.
2. **Sanal monitör deneyi:** Microsoft IddSample temel alınarak Windows Görüntü Ayarları'nda ikinci ekran görünür ve pencere bu ekrana taşınır. Sürücü yükleme/imzalama gereksinimleri test makinesinde ayrıca değerlendirilir.
3. **Genişletme entegrasyonu:** sürücü kareleri aynı kodlama/iletim hattına girer; Android'de taşınan pencere gösterilir. Tablet ayrılınca sanal ekran güvenle kaldırılır ve açık pencereler erişilebilir kalır.
4. **Kullanılabilirlik:** tek tıkla eşleştirme, ekran konumu/çözünürlük seçimi, gecikme ve görüntü kalitesi ölçümü. Dokunmatik/USB ancak çekirdek deneyim çalıştıktan sonra ele alınır.

## Başlıca riskler

- **Sürücü:** IddCx/UMDF, kurulum ve imzalama gereksinimleri en zor kısım. Yansıtma başarısı genişletmenin çalıştığı anlamına gelmez.
- **Gecikme:** Wi-Fi, kodlayıcı ve Android çözücü birlikte belirler; hedef sayı cihazlar üzerinde ölçülmeden vaat edilmez. Donanım kodlayıcısı yoksa yazılım kodlaması veya sınırlı kalite gerekir.
- **Bağlantı güvenliği:** yerel ağdaki başka istemcilerin bağlanmasını önlemek için eşleştirme ve oturum doğrulaması tasarlanır; gerçek kullanım öncesi aktarım güvenliği doğrulanır.
- **Uyumluluk:** GPU, Windows sürümü, Android codec desteği, çözünürlük ve ekran ölçeklendirmesi değişebilir. İlk destek matrisi test edilen cihazlarla sınırlı tutulur.

## Teknik dayanaklar

- Microsoft, [IddCx modelini](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/indirect-display-driver-model-overview) sanal monitörler için tanımlar ve [IddSample](https://learn.microsoft.com/en-us/samples/microsoft/windows-driver-samples/indirect-display-driver-sample/) örneğini sunar.
- [Windows.Graphics.Capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture) mevcut pencere/ekran karelerini almak içindir.
- Android [MediaCodec](https://developer.android.com/reference/android/media/MediaCodec) çözücüsü görüntüyü Surface'e verebilir.

Teknoloji gerekçeleri, kişisel öğrenme getirisi ve rakip değerlendirmesi için [TECHNOLOGIES.md](TECHNOLOGIES.md) dosyasına bak.
