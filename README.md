# AnyScreen

Windows bilgisayarının görüntüsünü Android telefon veya tablette göstermeyi, sonraki aşamada Android cihazı Windows için ikinci monitör olarak kullanmayı hedefleyen açık kaynak proje.

## Şu anki durum

Windows JPEG yansıtma prototipi derlendi ve yerel ekran yakalama kontrolünden geçti. İsteğe bağlı FFmpeg H.264 göndericisi ve Kotlin MediaCodec alıcısının kaynak kodu eklendi; FFmpeg ve Android SDK bu makinede kurulu olmadığı için H.264 yolu henüz doğrulanmadı. İkinci ekran oluşturulmuyor.

## İlk deneme

Yerel derleme, protokol ve ekran yakalama kontrolleri: `./scripts/check.ps1`. Android/FFmpeg/sanal monitör doğrulaması bu komuta dahil değildir.

Windows'ta .NET 10 SDK ile proje kökünde:

```powershell
dotnet run --project src/AnyScreen.Host
```

Konsoldaki `http://...:49370/?token=...` adresini aynı ağdaki Android cihazında aç. Ayrıntılar ve sınırlar: [GETTING_STARTED.md](GETTING_STARTED.md).

## Yol haritası

1. Gerçek cihazda yansıtma ve gecikme ölçümü; bağlantı kopmalarını gözleme.
2. Eklenen H.264/Android MediaCodec denemesini gerçek cihazda derleyip doğrulama.
3. Microsoft IddCx örneğiyle sanal monitör denemesi yapma.
4. Sanal monitör karelerini aktarım hattına bağlayarak genişletme modunu oluşturma.

Hedef bileşenler ve kapsam: [ARCHITECTURE.md](ARCHITECTURE.md). Teknolojiler, öğrenme hedefleri ve benzer ürünler: [TECHNOLOGIES.md](TECHNOLOGIES.md).

Sanal monitör deneyi için resmi IddSample alma ve entegrasyon planı: [driver/README.md](driver/README.md). WDK ve sürücü kurulumu henüz yapılmadı.
