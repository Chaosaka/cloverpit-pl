# Integracja CloverPit PL

CloverPit PL v1.0.3 dodaje język `pl` do CloverPit i Unholy Fusion w kompilacji Steam **22785177**. Dane obejmują **1 542 klucze I2 Localization** i **40 wariantów tekstur**. Rozmiary tekstur, format pikseli i poziomy mipmap odpowiadają zasobom źródłowym.

## Pliki zmieniane przez instalator

Ścieżki są względne wobec katalogu z `CloverPit.exe`.

| Ścieżka | Zmiana | Efekt |
| --- | --- | --- |
| `CloverPit_Data/ScriptingAssemblies.json` | Dopisuje `CloverPit.Polish.dll` i odpowiadający mu typ `16`. | Unity wykrywa moduł. |
| `CloverPit_Data/RuntimeInitializeOnLoads.json` | Dodaje `CloverPit.Polish.Locale.Initialize` z trybem `BeforeSceneLoad`. | Moduł rejestruje język przed wczytaniem sceny. |
| `CloverPit_Data/Managed/CloverPit.Polish.dll` | Kopiuje moduł z osadzonym `locale.gz`. | Udostępnia tłumaczenie, różnice pikseli i korekty interfejsu. |
| `CloverPit_Data/CloverPit-PL-BebasNeue.ttf` | Kopiuje czcionkę Bebas Neue Regular. | Uzupełnia polskie glify w TextMeshPro. |
| `CloverPit_Data/CloverPit-PL-Font-OFL.txt` | Kopiuje tekst SIL OFL 1.1. | Dołącza licencję fontu. |
| `CloverPit_Data/CloverPit-PL-chaos.png` | Kopiuje PNG po wybraniu dodatkowej naklejki. | Pokazuje Chaos obok Raccoin, gdy aktywny jest polski. |

Instalator potwierdza kompilację za pomocą SHA-256 pliku `Managed/Assembly-CSharp.dll`. Zachowuje wpisy CloverPit UA i innych modułów podczas aktualizacji obu manifestów. Pliki wykonywalne gry, sceny i oryginalne strumienie zasobów pozostają w wersji Steam. Podczas usuwania spolszczenia instalator usuwa własne pliki i wpisy oraz zmienia zapisany język na angielski, jeśli ustawiono wcześniej polski.

## Zachowanie w grze

| Obszar | Zachowanie po wybraniu polskiego |
| --- | --- |
| Język | Rejestruje `pl` i osobną pozycję **Polski**. Indeks języka `13` dotyczy tej kompilacji moda. |
| Teksty | Ładuje `pl.json`. Kompilacja sprawdza zgodność kluczy, znaczników i pól dynamicznych z oryginalną tabelą gry. |
| Czcionka | Korzysta ze standardowych fontów gry i dodaje brakujące polskie glify Bebas Neue. |
| Interfejs | Dopasowuje nagłówek liczby rund w bankomacie. Podpis mobilnej wersji wyrównuje do ikony na ekranie także podczas animacji po najechaniu. Koryguje odstępy polskich znaków w menu i napisów mnożników na tablicach. |
| Tekstury | Tworzy warianty w pamięci z oryginalnych pikseli. Dotyczy m.in. talizmanów, kart pamięci, plakatów, napisu „PAKIET PAMIĘCI”, graffiti „NIE UFAJ” i banera DLC. |
| Naklejka | Opcjonalny PNG 64 × 51 jest wyświetlany w scenie pokoju samodzielnie, obok Raccoin. |

Po zmianie języka moduł przywraca przypisania tekstur, ustawienia tekstu i czcionki. Naklejka polskiej wersji korzysta z oddzielnego pliku.

## Kod i zależności

| Plik | Rola |
| --- | --- |
| [pl.json](pl.json) | Tłumaczenie z kluczami I2 Localization. |
| [build_locale.py](build_locale.py) | Walidacja słownika i danych gry oraz budowanie `locale.gz`. |
| [clover_assets.py](clover_assets.py), [clover_pixels.py](clover_pixels.py) | Odczyt zasobów Unity i przygotowanie napisów na teksturach. |
| [Locale.cs](Locale.cs), [TextureEdit.cs](TextureEdit.cs), [TextLayout.cs](TextLayout.cs) | Rejestracja języka i zmiany tymczasowe w trakcie gry. |
| [ChaosSticker.cs](ChaosSticker.cs), [assets/chaos.png](assets/chaos.png) | Opcjonalna naklejka i jej umiejscowienie w pokoju. |
| [Installer.cs](Installer.cs), [UnityRegistration.cs](UnityRegistration.cs) | Instalacja, usuwanie i aktualizacja wpisów w manifestach. |
| [Build.ps1](Build.ps1) | Kompilacja modułu i instalatora. Skrypt zawiera listę referencji .NET i Unity. |

Budowanie korzysta z Pythona i GDI systemu Windows. Moduł odwołuje się do `Assembly-CSharp.dll`, TextMeshPro, TextCore, Unity UI i ImageConversion. Generator odczytuje klucze z `resources.assets` oraz metadane i strumienie pikseli z `sharedassets0.assets`, `sharedassets2.assets` i odpowiadających im plików `.resS`.

## Eksport PNG

Uruchom polecenie w katalogu źródłowym, aby wyeksportować 40 wariantów w rozmiarach gry.

```powershell
python .\build_locale.py --game 'D:\SteamLibrary\steamapps\common\CloverPit' --output .\build\textures --artwork
```

Przy integracji w projekcie Unity użyj linii z `pl.json` w tabeli I2 i przypisz PNG do wariantu języka polskiego dla odpowiadających im materiałów. Identyfikator języka i układ menu dopasuj do docelowej wersji projektu.
