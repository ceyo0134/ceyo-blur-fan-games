# Bclur — 3D Araç Savaşı Yarışı

Unity ile yazılmış, yüksek tempolu, arcade tarzı, araç savaşlı bir yarış oyunu. Sahne, pist, şehir,
araç modelleri, dokular, sesler ve arayüzün **tamamı koddan** üretilir (hazır model/doku/ses dosyası yok).
APK'yi GitHub Actions derler.

## Oyun

- **6 araç**: sen + 5 yapay zekâ rakip, **3 tur**, start ışıklı geri sayım, gerçek zamanlı sıralama.
- **Sürüş**: gaz, fren, geri vites, el freni, drift (drift bitince kısa hız artışı), araç-araç çarpışma,
  bariyer çarpması, pist dışına çıkma (çim alanda yavaşlama), hasar ve görsel ezilme.
- **6 araç modeli**: hız, hızlanma, yol tutuş ve dayanıklılığı farklı. 6 renk seçeneği.
- **Yapay zekâ**: yarış çizgisi, viraj hızı hesabı, sollama, mayın/elektrik alanından kaçınma,
  füzeden zikzakla kaçma, kalkan/dalga ile savunma. Agresif, dengeli ve savunmacı karakterler.
- **8 güçlendirme** (en fazla 3 tane taşınır):

| Güç | Etki |
|---|---|
| AVCI FÜZE | Öndeki (veya geri atışta arkadaki) rakibi takip eder, patlar, aracı savurur |
| İTME DALGASI | Çevredeki araçları iter, yakındaki füze/mayın/mermileri yok eder |
| MAYIN | Arkaya bırakılır ya da ileri fırlatılır, temas eden aracı havaya uçurur |
| ŞİMŞEK | Pistte 3 elektrik alanı oluşturur, içinden geçenleri yavaşlatır |
| LAZER | 3 hızlı yeşil enerji mermisi |
| NİTRO | Kısa süreli hız patlaması, mavi alev ve hız çizgileri |
| KALKAN | Saldırıları engelleyen enerji kalkanı (darbede dalgalanır) |
| TAMİR | Hasarı ve kaportadaki ezikleri onarır |

- **Puan / taraftar / kombo**: sollama, drift, isabet, imha, rakibi pistten savurma, kalkanla savunma.
  Arka arkaya hareketler komboyu (x10'a kadar) artırır, kombo taraftar kazancını katlar.
- **HUD**: Position 1/20, dikiz aynası (gerçek arka kamera) + dayanıklılık göstergesi, dönen mini harita
  (pist, rakipler, füzeler, mayınlar, güç noktaları), Laps, KM/H, puan/taraftar/kombo, bildirim akışı,
  güç yuvaları, hedef kilidi, uyarılar (füze, mayın, elektrik, ağır hasar, ters yön, son tur).
- **Görsel**: radyal hareket bulanıklığı (motion blur), bloom, renk derecelendirme, gölgeler, yansıma,
  sis, bulutlu akşam gökyüzü, farlar, fren lambaları ve stop ışığı izleri, kamera sarsıntısı.
- **Ses**: hıza ve vitese göre değişen motor sesi, drift, rüzgâr, patlama, çarpışma, elektrik, füze, lazer.
- **Sonuç ekranı**: araçların sıralaması ve süreleri, puan, taraftar ve ayrıntılı performans istatistikleri.

## Kariyer ve pistler

- **Kariyer:** 6 lig (Çaylak → Efsane), her ligde 4 etap ve 1 lider yarışı. Her etapta 3 ışık: ilk 3, taraftar hedefi, birincilik. Yeterli ışıkla lider yarışı açılır; lideri geçip ilk 3'e girersen sonraki lig ve liderin aracı açılır. Diğer araçlar toplam taraftarla açılır. İlerleme telefonda kaydedilir.
- **Hızlı yarış:** pist, yön (normal/ters) ve tur sayısı seçilir; tüm araçlar açıktır.
- **5 pist:** Merkez Gece (neon, ıslak yol), Liman (gün batımı, konteynerler, vinçler), Sanayi (yağmurlu gece, tanklar, bacalar), Sahil Yolu (altın saat, deniz, palmiyeler), Otoban Gece (ışıklı tabela köprüleri). Her biri ters yönde de sürülebilir.

## Kontroller

| | Klavye | Oyun kolu |
|---|---|---|
| Gaz / Fren-Geri | W / S (veya oklar) | A / B (veya sol çubuk) |
| Direksiyon | A / D (veya oklar) | Sol çubuk |
| El freni / Drift | Space | X |
| Güç kullan (ileri) | E / F | RB |
| Güç kullan (geri) | Q / R | LB |
| Güç değiştir | Tab / Shift | Y |
| Arkaya bak | C | — |
| Duraklat | Esc | Start |

Telefonda ekrana dokununca dokunmatik butonlar çıkar.

## APK derleme

1. GitHub'da **Actions → APK Derle → Run workflow**.
2. Bitince **Releases** sayfasında `CeyoStudio.apk` hazır olur:
   https://github.com/ceyo0134/ceyo-blur-fan-games/releases/latest/download/CeyoStudio.apk

Gerekli secret'lar (bir kere): Settings → Secrets and variables → Actions

- `UNITY_EMAIL`: Unity hesabının e-postası
- `UNITY_PASSWORD`: Unity hesabının şifresi

## Klasörler

- `Assets/Scripts/Core`: oyun yöneticisi (`Game`), puan sistemi, kaynak/doku üretimi, mesh üretici
- `Assets/Scripts/Track`: pist (spline, sınırlar, yol mesh'i) ve şehir (binalar, köprüler, lambalar, oklar)
- `Assets/Scripts/Car`: araç fiziği ve hasarı, araç modeli üretimi, yapay zekâ, oyuncu girdisi
- `Assets/Scripts/Combat`: güçlendirmeler, toplama noktaları, füze/lazer/mayın/şimşek/dalga
- `Assets/Scripts/FX`: parçacık efektleri, ses sentezi, kamera ve post-efekt
- `Assets/Scripts/UI`: HUD, menüler, sonuç ekranı, dokunmatik kontroller
- `Assets/Resources/Shaders`: oyunun shader'ları (yüzey, parçacık, kalkan, gökyüzü, motion blur/bloom)
- `Assets/Editor/CeyoBuild.cs`: Android derleme ayarları


## Kaynaklar

- **Pist taramaları** (`Assets/Resources/Scan`, fotogrametri; küçültüldü, kırpıldı, ölçeklendi, pist yolu ve çarpışmalar bize ait; Creative Commons Attribution 4.0, https://creativecommons.org/licenses/by/4.0/):
  - **Osaka downtown** — matousekfoto (https://sketchfab.com/matousekfoto), kaynak: https://sketchfab.com/3d-models/osaka-downtown-53e0980d555a4af6b921cc00c208e4a3
  - **Skid Row, Los Angeles, CA, USA** — Brian Trepanier (CMBC) (https://sketchfab.com/CMBC), kaynak: https://sketchfab.com/3d-models/skid-row-los-angeles-ca-usa-4584bd7fbce74d8a85f73b51b316a9c5
- **Araç modelleri:** Ceyo City projesinden (`Assets/Resources/KCars`). Sketchfab, CC Attribution 4.0 (https://creativecommons.org/licenses/by/4.0/). Modeller dönüştürüldü, marka logoları kaldırıldı, yeniden adlandırıldı.

| Oyundaki ad | Kaynak model | Sahibi |
|---|---|---|
| Arrow Strale | 2017 McLaren 720S | ddiaz-design |
| Corvallo Rosso | 2013 Ferrari 458 Spider | ddiaz-design |
| Nisora Kaze GT | 2017 Nissan GT-R Premium | adrianaflak09 |
| Bavaro M-Spor | BMW M3 (G80) | alex20010804 |
| Rüzgar GT | Toyota Supra | skudgee |
| Lodos Coupe | Porsche 911 (930) Turbo 1975 | Lexyc16 |
| Serçe Hatch | Honda Civic Type R -98 (Free Asset) | tiedtke |
| Pikolo | Asti Stradale '89 - Low poly model | DanielZhabotinsky |
| Sedan Klasik | Oldsmobile Cutlass Supreme Sedan '71 | barbo-autos |
| Yolcu Steyşın | Fairheaven SW '84 - Low poly model | DanielZhabotinsky |
| Patron SUV | 2021 Toyota RAV4 Hybrid | tonielpro520 |
| Dağcı 4x4 | Jeep Wrangler (free) | Dfuxxc |
| Bozkır Pikap | Doutrive '78 - Low poly model | DanielZhabotinsky |
| Aile Van | 2003 Chevrolet Express GMC Savana 2500 Cargo Van | ddiaz-design |

- **Kenney araç modelleri** (yalnızca yedek model olarak): [Kenney Car Kit](https://kenney.nl/assets/car-kit) (CC0). `Assets/Resources/Cars`; lisans `KENNEY_LICENSE.md`.
- **Güç ikonları:** Oyuncunun kendi tasarımı (`Assets/Resources/PowerIcons`).
- **ESTATE G aracı:** Opel Astra G Caravan modeli. Taban gövde ve tekerlekler: Saintsrider, "Opel Astra G Caravan 2000", [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/) (Thingiverse). Ayrıntılı model: proomer34 (MIT), github.com/proomer34/opel-astra-g-3d. Oyun için sadeleştirildi (yaklaşık 45 bin üçgen), marka rozetleri, plaka ve iç aksamlar çıkarıldı; oyunda marka adı kullanılmıyor. Opel ve markaları sahiplerine aittir, bu proje onlarla bağlantılı değildir.
- **Ek 45 araç:** Arkadaş yapımı modeller, oyun için sadeleştirildi (yaklaşık 24 bin üçgen), boya malzemesi oyunda atanıyor.
- **Dönüştürücü:** `tools/kcar_export.py` (Ceyo City `CarData` → `Resources/KCars`).

## Etkinlik türleri

- **Yarış:** Klasik tur yarışı.
- **Kontrol noktası:** Rakipsiz, süreye karşı; her kapı süre kazandırır.
- **Yıkım:** 100 sn içinde parlayan hedefleri vur ya da rakiplere güçle isabet ettir.
- **Hardcore:** Güçsüz saf yarış (Hızlı yarış menüsünden).
- Her modda yolda **taraftar simgeleri** bulunur.

## Lisans / License

**© 2026 Ceyo Studio (ceyo0134). Tüm hakları saklıdır / All rights reserved.**

Bu oyunun kodunun veya herhangi bir parçasının izinsiz kopyalanması, kullanılması, değiştirilmesi ve dağıtılması yasaktır. Ayrıntılar: [LICENSE.md](LICENSE.md).
Copying, using, modifying or distributing the code or any part of this game without permission is prohibited. Details: [LICENSE.md](LICENSE.md).

Üçüncü taraf araç modelleri kendi lisanslarına (CC BY 4.0 / CC0) tabidir. Third-party car models remain under their own licenses (CC BY 4.0 / CC0).

### Dokular / Textures
Yol, bariyer, kaldırım ve beton dokuları **Poly Haven** (https://polyhaven.com) CC0 PBR dokularıdır (asphalt_track, concrete_wall_004, concrete_floor_02, cobblestone_pavement). CC0: atıf gerekmez / No attribution required. Arayüz yazı tipi **Rajdhani** (SIL OFL 1.1).


## Sokak eşyaları / Street props
Lamba, yangın musluğu, pano ve beton bariyer modelleri [Poly Haven](https://polyhaven.com) (CC0, kredi gerekmez; kaynak belirtilir) kaynaklıdır, mobil için sadeleştirilmiştir.
