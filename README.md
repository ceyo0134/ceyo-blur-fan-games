# ceyo-blur-fan-games

Unity oyun gelistirme alani. Kod burada yazilir, APK'yi GitHub Actions derler.

## Nasil calisir

1. `Assets/Scripts` icindeki kodlar oyunu olusturur. Baslangic icin `Boot.cs` icinde kucuk bir oyun var (kos, zipla, altin topla).
2. GitHub'da **Actions → APK Derle → Run workflow** ile derleme baslar.
3. Bitince **Releases** sayfasinda `CeyoStudio.apk` hazir olur:
   https://github.com/ceyo0134/ceyo-blur-fan-games/releases/latest/download/CeyoStudio.apk

## Gerekli secret'lar (bir kere)

Settings → Secrets and variables → Actions bolumune ekle:

- `UNITY_EMAIL`: Unity hesabinin e-postasi
- `UNITY_PASSWORD`: Unity hesabinin sifresi

## Klasorler

- `Assets/Scripts`: oyun kodu
- `Assets/Editor/CeyoBuild.cs`: Android derleme ayarlari
- `Packages/manifest.json`: Unity paketleri
- `.github/workflows/build-apk.yml`: APK derleme akisi
