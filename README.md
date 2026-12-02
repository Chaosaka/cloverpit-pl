# CloverPit po polsku

Fanowskie spolszczenie **CloverPit** i dodatku **Unholy Fusion** na Windows. CloverPit PL **v1.0.2** obsługuje kompilację Steam **22785177** i obejmuje **1 542 wpisy tekstowe** oraz **40 wariantów tekstur**.

[Pobierz CloverPit PL v1.0.2](https://github.com/Chaosaka/cloverpit-pl/releases/download/v1.0.2/CloverPit-PL-v1.0.2-22785177.zip) · [Wydania](https://github.com/Chaosaka/cloverpit-pl/releases) · [Zrzuty ekranu](screenshots/README.md) · [Instalacja ręczna](MANUAL.md) · [Dokumentacja techniczna](INTEGRATION.md)

Po polsku są menu, dialogi, opisy talizmanów, karty pamięci i napisy końcowe. Przetłumaczone napisy na przedmiotach zachowują pikselową stylistykę gry. „PAKIET PAMIĘCI” wygląda jak złożony z papierowych wycinków, a szyld bankomatu zachowuje napis **ATM**. Polskie znaki korzystają z tej samej rodziny Bebas Neue co tekst pozostałych wersji łacińskich.

## Instalacja

1. Zamknij CloverPit i rozpakuj ZIP.
2. Uruchom `CloverPit-PL.exe`. Instalator wyszukuje grę w bibliotekach Steam. W razie potrzeby wskaż folder z `CloverPit.exe`.
3. Jeśli chcesz, zaznacz **Dodatkowa naklejka Chaos**. Kliknij **Zainstaluj polski**, a po zakończeniu zamknij instalator.
4. Uruchom grę ze Steam i wybierz **Polski** na ekranie wyboru języka lub w ustawieniach dostępności.

Opcjonalna naklejka wygląda zza krawędzi półki obok Raccoin, gdy aktywny jest polski. Aby ją wyłączyć, ponownie uruchom instalator i zainstaluj spolszczenie z odznaczonym polem.

## Zgodność z CloverPit UA

**CloverPit PL v1.0.2** i **CloverPit UA v1.2.6** można instalować w dowolnej kolejności w tej samej kopii gry. W menu pojawiają się osobne pozycje **Polski** i **Українська**. Gra przełącza teksty i tekstury przy zmianie języka. Naklejka Chaos ma osobne ustawienia w każdym tłumaczeniu.

Jeśli używasz wcześniejszej wersji CloverPit UA, zaktualizuj ją do **v1.2.6** przed instalacją lub usuwaniem tłumaczeń. [CloverPit UA](https://github.com/Chaosaka/cloverpit-ua)

## Instalacja ręczna i odinstalowanie

[Instrukcja ręczna](MANUAL.md) opisuje instalację z plików w katalogu `manual/` i usuwanie wpisów własnego modułu. W instalatorze przycisk **Usuń polski** usuwa spolszczenie. Jeśli w ustawieniach gry wybrano polski, instalator przełącza ten zapis na angielski.

## Budowanie

Potrzebujesz Windows, PowerShell, Pythona 3.10 lub nowszego, kompilatora C# z .NET Framework oraz plików CloverPit ze Steam w kompilacji **22785177**. Uruchom polecenie w katalogu źródłowym.

```powershell
.\Build.ps1 -GamePath 'D:\SteamLibrary\steamapps\common\CloverPit'
```

Pliki `CloverPit-PL.exe` i `CloverPit.Polish.dll` pojawią się w katalogu `build/`. [Dokumentacja techniczna](INTEGRATION.md) opisuje pliki zmieniane przez instalator, zależności i eksport tekstur.

## Autorstwo i licencja

Projekt lokalizacji przygotował **Chaosaka**. Oryginalny kod źródłowy i narzędzia projektu są dostępne na licencji [MIT](LICENSE).

Dołączone glify Bebas Neue Regular autorstwa Ryoichiego Tsunekawy są objęte licencją [SIL Open Font License 1.1](assets/BebasNeue-OFL.txt). Prawa do gry, jej zasobów i oprawy należą do odpowiednich właścicieli. CloverPit i Unholy Fusion stworzyło Panik Arcade, a wydało Future Friends Games.
