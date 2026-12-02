# İlk kez açma

1. Unity Hub üzerinden bir **Unity 6 LTS** editörü kur. Geçici hedef 6.3 LTS; kesin sürüm kurulu editörden okunacak. İlk deneme için ek mobil platform modülü gerekmiyor.
2. PowerShell aç ve çalıştır:

   ```powershell
   cd D:\Game\Match3Workshop
   .\Scripts\Prepare-Unity.ps1
   ```

   Betik Unity bulunamadığını söylerse kurulumun tamamlandığını kontrol et. Birden çok sürüm veya özel konum varsa gerçek `Unity.exe` yolunu `-EditorPath` ile ver. Betik mevcut sürüm/paket ayarlarını değiştirmez.

3. Unity Hub → **Projects → Add → Add project from disk** ile `D:\Game\Match3Workshop` klasörünü ekle ve aç.
4. Derleme bitince **Tools → Match3 Workshop → Open Playable Scene** seç ve üstteki **Play** düğmesine bas. **Game** sekmesini aç.
5. Bir kristale, ardından yanındakine tıkla veya kristali bir yöne sürükle. İlk hedef 22 hamlede 18 yeşil **sekizgen zümrüt** toplamak. Normal eşleşmesiz takas hamle tüketmez. **Yeniden** yeniden başlatır. **İpucu** ücretsizdir.

Dört veya daha çok aynı renk kristali eşleştirince çizgili özel kristal oluşur. Bunu herhangi bir komşusuyla değiştir: çizgi yönündeki satır veya sütun temizlenir. Patlama başka özel kristale ulaşırsa o da çalışır. Zincirler daha çok puan getirir; kalan hamleler kazanma bonusu olur.

Üç bahçe var; kazanınca sonraki açılır. Rekorlar, yıldızlar, açık bölümler ve tercihler cihazda kaydedilir. Yarım kalan tahta kaydedilmez. **Mola / Ayar** veya **Esc** ile duraklatabilir, sesi kapatabilir ve hareketleri azaltabilirsin. Klavye: oklarla odak değiştir, Enter/Space ile seç, H ile ipucu al.

Sahne ilk açılışta otomatik oluşturulur. Inspector üzerinden sürükleyip bağlayacağın bir nesne yok. Kristaller artık farklı şekillerde, parlak ve gölgelidir. Takas, geri alma, düşme ve dolum hareketleri akıcı animasyonlarla gösterilir. Dokuz saniye hamle yapmazsan kısa bir otomatik ipucu belirir.

Unity'yi beklerken kuralları çalıştırmak için:

```powershell
pwsh -NoProfile -File .\Scripts\Test-Core.ps1
```

Bu komut oyun kurallarını derleyip sınar. Unity derlemesi veya Play Mode testi yerine geçmez. Kırmızı Console hatası görürsen ilk hata metnini paylaş; oyunda bir sorun görürsen yaptığın hamleyi ve beklediğin sonucu belirt.
