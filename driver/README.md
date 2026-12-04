# Sanal monitör deneyi: IddSample

**Durum:** Microsoft örneğinin giriş noktaları incelendi; AnyScreen sürücüsü henüz yazılmadı, derlenmedi veya kurulmadı. Bu makinede WDK görünmüyor. Buradaki dosyalar sürücü kurmaz ve Windows ekran ayarlarını değiştirmez.

## 1. Örneği hazırlama

`prepare-iddsample.ps1` Microsoft'un [Windows-driver-samples / video/IndirectDisplay](https://github.com/microsoft/Windows-driver-samples/tree/main/video/IndirectDisplay) klasörünü seyrek Git checkout ile `driver/upstream-windows-driver-samples` altına indirir ve kullanılan commit kimliğini `UPSTREAM_COMMIT.txt` dosyasına kaydeder. İndirilen upstream klasör `.gitignore` kapsamındadır; değişiklikleri kendi kodumuz gibi göstermeyiz. İndirme için ağ bağlantısı gerekir.

Örnekte iki ayrı parça var: `IddSampleDriver` Windows'a dolaylı ekranı bildirir, `IddSampleApp` `SwDeviceCreate` ile yazılımsal aygıtı oluşturur ve kapatınca aygıtı kaldırır. Örnek sürücü `D0Entry` sırasında tek monitör bildirir; `SwapChainProcessor::RunCore` kareleri alır fakat henüz başka bir uygulamaya iletmez. [Microsoft örnek açıklaması](https://learn.microsoft.com/en-us/samples/microsoft/windows-driver-samples/indirect-display-driver-sample/).

## 2. İlk kabul deneyi

1. Visual Studio ve uyumlu Windows SDK/WDK ile resmi örneği ayrı bir test ortamında derle. INF, test imzası ve aygıt kurulumu WDK gerektirir; örneğin INF dosyası ürün için hazır değildir. Bu repo sürücü kurulumunu otomatikleştirmez.
2. Örnek uygulama aygıtı açınca Windows Görüntü Ayarları'nda ikinci ekranın göründüğünü ve bir pencerenin o ekrana taşınabildiğini doğrula.
3. `dotnet run --project src/AnyScreen.Host -- --list-displays` ile Windows ekran aygıt adını bul. `--display-device "\\.\DISPLAYn" --capture-check` ile o ekrandan geçerli JPEG alınıp alınamadığını kontrol et. Ekran sayısı değişebildiği için `--display-device`, sıra numarasından daha açıktır.
4. Yakalama çalışırsa hostu aynı `--display-device` değeriyle başlat. Böylece sanal ekranın kareleri, ilk denemede var olan JPEG veya isteğe bağlı H.264 aktarımına girer. Android'de taşınan pencerenin görünmesi bu aşamanın kabul koşuludur.
5. Örnek uygulamayı kapatınca sanal ekranın kaybolduğunu ve açık pencerelerin ulaşılabilir kaldığını kontrol et.

Bu yolun **çalışacağı henüz kanıtlanmadı**: GDI `CopyFromScreen` sanal ekranı yakalayamazsa sürücünün swapchain karelerinin ayrıca dışarı aktarılması gerekir.

## 3. Doğrudan kare aktarımı gerekirse

| Nokta | Yapılacak değişiklik |
| --- | --- |
| `IddSampleDriver/Driver.cpp` → `SwapChainProcessor::RunCore` | Alınan DXGI yüzeyinden hızlı GPU kopyası yap; örnek döngüdeki acquire/finish/release sırasını koru. Ağ ve H.264 işlerini bu döngüde çalıştırma. |
| Sürücü → kullanıcı uygulaması | İlk araştırma seçeneği: tek üretici/tek tüketici paylaşımlı kare tamponu ve küçük bir kontrol kanalı. Piksellerin biçimi, boyut/stride, kare sıra numarası ve kopma durumu açıkça tanımlanacak; IPC yöntemi gerçek ölçüme göre kesinleşecek. |
| AnyScreen host | `IFrameSource` için yeni sanal ekran kaynağı ekle; mevcut `MjpegStreamService`/`H264StreamService` yayın yollarını kullan. |
| Yaşam döngüsü | Android ayrılınca oturumu bitir, sürücünün monitör ayrılışını güvenle bildir, pencerelerin erişilebilirliğini kontrol et. |

Microsoft'un [swapchain callback](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/iddcx/nc-iddcx-evt_idd_cx_monitor_assign_swapchain) ve [FinishedProcessingFrame](https://learn.microsoft.com/en-us/windows-hardware/drivers/ddi/iddcx/nf-iddcx-iddcxswapchainfinishedprocessingframe) sözleşmesi sürücü döngüsünün sınırlarını belirler. Ürünleştirme sırasında INF kimlikleri, benzersiz `DeviceGroupId`, imzalama, kurulum/kaldırma ve çökme toparlanması ayrıca ele alınacak.
