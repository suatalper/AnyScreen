# H.264 deneme protokolü (ASV1)

Bu protokol `src/AnyScreen.Host/Streaming/H264StreamService.cs` ile `android-client` arasındaki ilk deneysel sözleşmedir. HTTP yanıtı `GET /h264?token=...` üzerinden akar. HTTP durum kodu 200 değilse alıcı çözmeyi başlatmaz. Her bağlantı yeni bir FFmpeg işlemi ve yeni H.264 akışı açar. Aynı anda yalnızca bir izleyici desteklenir; JPEG tarayıcı akışı ile H.264 alıcısı aynı yayın yuvasını paylaşır.

| Alan | Uzunluk | İçerik |
| --- | --- | --- |
| Sihirli sayı | 4 bayt | ASCII `ASV1` |
| Genişlik | 2 bayt | İşaretsiz, büyük bayt sırası |
| Yükseklik | 2 bayt | İşaretsiz, büyük bayt sırası |
| Kare hızı | 1 bayt | 1–30 |
| Erişim birimi uzunluğu | Her karede 4 bayt | İşaretsiz, büyük bayt sırası; üst sınır 8 MiB |
| Erişim birimi | Değişken | Annex B H.264 NAL dizisi; AUD ile başlar |

Kodlayıcı `aud=1`, `repeat-headers=1`, `bframes=0` ve yaklaşık iki saniyelik anahtar kare aralığıyla başlatılır. İlk erişim biriminde SPS ve PPS beklenir. Android istemcisi bunları MediaCodec `csd-0`/`csd-1` alanlarına koyar, video paketlerinden SPS/PPS/AUD birimlerini çıkarır ve kalan NAL verisini çözücüye iletir. Sunucu ve alıcı arasındaki zaman damgası şimdilik kare sayısı ile kare hızından hesaplanır; bu, gerçek gecikme ölçümü için yeterli değildir.

Bu sürümde ses, dokunmatik, şifreleme, kalite uyarlaması, yeniden eşleştirme ve sürüm pazarlığı bulunmaz. Her iki tarafın gerçek cihazda çalışması henüz doğrulanmadı.
