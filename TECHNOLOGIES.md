# AnyScreen — teknoloji ve ürün araştırması

> Uygulama notu (4 Aralık 2026): JPEG prototipi derlendi. İsteğe bağlı FFmpeg H.264 göndericisi ve Kotlin MediaCodec alıcısı eklendi; FFmpeg ve Android SDK eksik olduğundan bu yol henüz doğrulanmadı.

> 4 Aralık 2026. Bu belge hedef teknoloji ve öğrenme planıdır; mevcut JPEG prototipi için GETTING_STARTED.md dosyasına bak.

## 1. Teknoloji listesi ve işlevleri

| Teknoloji | Ne işe yarar? | AnyScreen'de kullanımı | Aşama |
| --- | --- | --- | --- |
| C# / .NET | Windows uygulaması ve iş mantığı geliştirir | Bağlantı ekranı, mod seçimi, ayarlar, oturum yönetimi | İlk prototip |
| Windows.Graphics.Capture | Var olan ekranın/pencerenin görüntüsünü yakalar | **Yansıt** modu için kare kaynağı; sanal monitör oluşturmaz | İlk prototip |
| C++ + Windows Driver Kit + UMDF/IddCx | Windows'a dolaylı/sanal monitör tanıtan sürücüyü geliştirir | **Genişlet** modu için Windows'un ikinci ekran oluşturması ve kareleri vermesi | İkinci aşama |
| Media Foundation H.264 kodlayıcı | Ham görüntü karelerini sıkıştırılmış video akışına çevirir | Ağ üzerinden taşınacak veri miktarını azaltır; donanım kodlayıcısı varsa kullanımı denenir | İlk prototip |
| TCP/IP (yerel ağ) | Cihazlar arası oturum ve veri aktarımı | İlk çalışan akış ve kontrol mesajları; performans yetersizse görüntü aktarımı yeniden tasarlanır | İlk prototip |
| Kotlin + Android SDK | Android için yerel uygulama geliştirir | Tablet/telefon bağlantısı, görüntü yüzeyi ve kullanıcı arayüzü | İlk prototip |
| Android MediaCodec + Surface | Cihazın video çözücüsüyle kareleri ekrana verir | Gelen H.264 görüntüsünü gösterir; düşük gecikme desteği cihaza göre değerlendirilir | İlk prototip |
| Git + ölçüm araçları | Sürümleme ve performans gözlemi | Modülleri ayrı geliştirme; kare hızı, uçtan uca gecikme ve bağlantı kaybını izleme | Sürekli |

**Seçim gerekçesi:** C# bildiğin Windows uygulama işlerinde hızlı başlangıç sağlar. Windows sürücüsü için C++/WDK, Android alıcı için Kotlin gerekir. Genişletme yalnızca ekran yakalamayla çözülemez; IddCx sürücüsü asıl teknik eşiktir. H.264 ve MediaCodec ilk uyumluluk denemesi için somut bir çift oluşturur; bütün cihazlarda aynı gecikmeyi garanti etmez.

## 2. Senin mevcut seviyene göre kazanımlar

Senin paylaştığın deneyim: Astro ile web geliştirme, C# ile nesne yönelimli programlama/Windows Forms, veritabanlarının temel mantığı ve algoritma/veri yapıları dersleri. Projede tamamlanmış bir ekran aktarımı veya sürücü kodu bulunduğuna dair kayıt yok; aşağıdakiler **bu projeyi yaptığında** kazanacağın becerilerdir.

| Bildiğin alan | Bu projede somut olarak ilerleyeceğin nokta |
| --- | --- |
| C# ve OOP | Windows UI ile oturum/akış işini ayırma; durum yönetimi, asenkron işlem ve hata toparlama |
| Web uygulaması | Tarayıcı dışındaki Windows/Android uygulama yaşam döngüsü ve cihazlar arası iletişim |
| Algoritmalar / veri yapıları | Kare kuyruğu, bellek kullanımı, eski kareyi atma ve gecikme/kalite dengesini ölçme |
| Temel veritabanı bilgisi | İlk sürümde veritabanı zorunlu değil; cihaz tercihleri için yerel ayar saklama yeterli |
| Portföy hedefi | Gerçek cihazlarda çalışan yansıtma ve genişletmeyi ayrı ayrı gösteren ölçülebilir bir sistem projesi |

**Zorluk sırası:** C# oturum arayüzü < Android görüntü alıcısı ve ağ akışı < gerçek zamanlı kodlama/performans < IddCx sürücüsü ve dağıtımı. Bu tahmin, kişisel kod değerlendirmesi değil, paylaştığın geçmiş ile modüllerin teknik karmaşıklığının karşılaştırmasıdır.

## 3. Aynı kapsamda ürün var mı?

**Evet.** “Windows ekranını Android cihaza yansıt veya ayrı monitör olarak genişlet” işlevi tek başına yeni değil.

| Ürün | Doğrulanmış benzer kapsam | AnyScreen için sonuç |
| --- | --- | --- |
| [spacedesk](https://www.spacedesk.net/) | Windows ekranını Android dahil başka cihazlara ek ekran/yansıtma olarak, ağ üzerinden aktarır | Aynı temel kullanım senaryosunda doğrudan rakip |
| [SuperDisplay](https://superdisplay.app/help/) | Android cihazı Windows için sanal ekran yapar; çoğaltma ve USB bağlantısı da sunar | Düşük gecikme, kalem ve kablolu kullanım açısından güçlü karşılaştırma |
| [Duet Display](https://www.duetdisplay.com/help-center/how-to-connect-ipad-iphone-or-android-wirelessly) | Android dahil cihazlarda kablosuz yansıtma/genişletme sunar | Geniş cihaz desteği ve kurulum deneyimiyle rekabet eder |
| [DisplayMaster (açık kaynak)](https://github.com/Tidesx3/DisplayMaster) | Windows → Android genişletme/yansıtma, Wi-Fi/USB, dokunmatik ve kalem özelliklerini listeler | Açık kaynak tarafta da benzer proje var; lisansı ve kodu ayrıca incelemeden kopyalama varsayımı yapılmaz |

**Ürün kararı:** Bu iki mod tek başına ayırt edici özellik değil. Başlangıç için Windows → Android yerel ağda çalışan, kolay kurulan ve anlaşılır iki modlu bir uygulama yapalım. Sonraki farklılaşma için gerçek cihaz testleriyle kanıtlanabilecek bir yön seçmek gerekir: örneğin hesap gerektirmeyen hızlı eşleştirme, eski Android cihazlara destek veya anlaşılır gecikme/kalite ayarları. Bunlar mevcut bir üstünlük iddiası değil, test edilmesi gereken ürün hedefleridir.

## 4. Resmî teknik kaynaklar

- Microsoft: [Indirect Display Driver Model](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/indirect-display-driver-model-overview), [IddSample](https://learn.microsoft.com/en-us/samples/microsoft/windows-driver-samples/indirect-display-driver-sample/), [IddCx nesneleri/swapchain](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/iddcx-objects).
- Microsoft: [Windows.Graphics.Capture](https://learn.microsoft.com/en-us/windows/uwp/audio-video-camera/screen-capture), [Media Foundation H.264 encoder](https://learn.microsoft.com/en-us/windows/win32/medfound/h-264-video-encoder).
- Android: [MediaCodec API](https://developer.android.com/reference/android/media/MediaCodec), [MediaFormat düşük gecikme anahtarı](https://developer.android.com/reference/android/media/MediaFormat#KEY_LOW_LATENCY).

Bu mimari ve araştırma dosyaları projede izlenir. `.gitignore` içine alınmazlar; böylece ileride kodla birlikte gözden geçirilip güncellenebilirler.
