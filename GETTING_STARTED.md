# İlk yansıtma prototipi

## Yerel otomatik kontroller

Proje kökünde `./scripts/check.ps1` çalıştır. Bu komut Windows hostu derler; H.264 kare sınırı, komut seçenekleri, MJPEG bağlantı temizliği ve yakalama/aktarım hatası kontrollerini çalıştırır; ardından bilgisayarda tek kare yakalamayı doğrular. .NET 10 SDK gerekir. Android uygulamasını, gerçek ağ aktarımını, FFmpeg kodlayıcısını veya sanal monitör sürücüsünü bu kontroller doğrulamaz.

Bu sürüm Windows'un **birincil ekranını** aynı yerel ağdaki Android cihazın tarayıcısında gösterir. Henüz ikinci monitör oluşturmaz. Akış, geçici bir teknik deneme olarak JPEG karelerinden oluşur; hedef mimarideki H.264/MediaCodec ve Android uygulaması henüz uygulanmadı.

## Çalıştır

1. Windows bilgisayarda .NET 10 SDK kurulu olmalı.
2. Proje kökünde PowerShell açıp `dotnet run --project src/AnyScreen.Host` çalıştır.
3. Konsolda çıkan `http://...:49370/?token=...` adresini aynı yerel ağdaki Android telefon/tabletin tarayıcısına gir.
4. Windows Güvenlik Duvarı sorarsa **özel ağ** erişimine izin ver. Oturumu bitirmek için konsolda `Ctrl+C`.

Yalnızca bilgisayarda ekran yakalamayı kontrol etmek için `dotnet run --project src/AnyScreen.Host -- --capture-check` komutunu kullanabilirsin; görüntü dosyası kaydetmez veya ağ sunucusu açmaz.

Birden çok ekran varsa önce `dotnet run --project src/AnyScreen.Host -- --list-displays` ile numaraları gör. Örneğin ikinci ekranı paylaşmak için `dotnet run --project src/AnyScreen.Host -- --display 2` çalıştır. İstersen `--fps 15`, `--width 960` ve `--port 49371` seçenekleriyle akış hızını, azami genişliği ve portu ayarlayabilirsin. Varsayılanlar birincil ekran, 10 fps, 1280 piksel ve 49370 portudur.

Sanal ekran gibi sonradan eklenen ekranlarda aygıt adını seçmek için `--list-displays` çıktısındaki adı `--display-device "\\.\DISPLAYn"` olarak verebilirsin. Numara makineye göre değişeceğinden çıktıda gördüğün gerçek adı kullan. Sürücü hazırlığı: [driver/README.md](driver/README.md).

Bağlanamıyorsan iki cihazın aynı ağda ve birbirine erişebilir olduğundan emin ol. Listede VPN veya sanal adaptör adresleri de görünebilir; bilgisayarın Wi-Fi/Ethernet adresini kullan. Ağın istemci yalıtımı da bağlantıyı engelleyebilir.

## Sınırlar ve sıradaki iş

### İsteğe bağlı H.264 denemesi

FFmpeg'in `libx264` kodlayıcısı içeren bir sürümünü kurduysan Windows tarafını `dotnet run --project src/AnyScreen.Host -- --ffmpeg "C:\FFmpeg\bin\ffmpeg.exe"` ile başlat. `android-client` klasörünü Android Studio'da açıp uygulamayı derle; uygulamaya konsoldaki aynı `http://.../?token=...` adresini gir. Uygulama adresi `/h264` akışına çevirir. Android Studio, Android SDK, Gradle ve JDK 17 gereklidir. Bu çalışma ortamında FFmpeg ve Android SDK kurulu olmadığı için H.264 yolunun çalışması henüz doğrulanmadı; tarayıcıdaki JPEG denemesi varsayılan olarak kullanılabilir.

Paket biçimi: [H264_PROTOCOL.md](H264_PROTOCOL.md). Bu deneme aynı yerel ağdaki güvenilir cihazlar içindir; HTTP trafiği şifrelenmez.

- İlk denemede tek izleyici bulunur; ekran, azami genişlik (varsayılan 1280 piksel) ve kare hızı (varsayılan yaklaşık 10 kare/saniye) seçilebilir.
- Bağlantı HTTP ve oturum adresi tek kullanımlık rastgele anahtar içerir; görüntü şifrelenmez. Yalnızca güvendiğin yerel ağda kullan, adresi paylaşma.
- Tarayıcı MJPEG akışı kesilirse veya yeni kareler gelmezse durum mesajı gösterip yeniden bağlanmayı dener. Sunucu bir kareyi yakalayamazsa hatayı konsola yazar ve oturumu kapatır; sonraki bağlantı yeniden deneyebilir. Bu toparlanma davranışı henüz gerçek Android cihazında doğrulanmadı.
- Sonraki teknik adımlar: gerçek cihazda gecikme ölçümü, H.264 yolunu gerçek cihazda doğrulama ve gecikme ölçümü, ardından IddCx sanal monitör deneyi.
