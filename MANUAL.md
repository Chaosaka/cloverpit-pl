# Ręczna instalacja CloverPit PL

Archiwum CloverPit PL obsługuje wersję Steam dla Windows, kompilacja **22785177**. Możesz zainstalować spolszczenie z katalogu `manual/` bez uruchamiania instalatora.

1. Zamknij grę i rozpakuj ZIP. Otwórz folder zawierający `CloverPit.exe`.
2. Zachowaj kopie bieżących plików `CloverPit_Data/ScriptingAssemblies.json` i `CloverPit_Data/RuntimeInitializeOnLoads.json`.
3. Skopiuj pliki z `manual/` do następujących miejsc.

   | Plik z archiwum | Miejsce docelowe | Funkcja |
   | --- | --- | --- |
   | `CloverPit.Polish.dll` | `CloverPit_Data/Managed/` | Moduł spolszczenia |
   | `CloverPit-PL-BebasNeue.ttf` | `CloverPit_Data/` | Polskie glify Bebas Neue |
   | `CloverPit-PL-Font-OFL.txt` | `CloverPit_Data/` | Licencja dołączonej czcionki |
   | `CloverPit-PL-chaos.png` | `CloverPit_Data/` | Opcjonalna naklejka Chaos |

4. W `ScriptingAssemblies.json` dopisz `"CloverPit.Polish.dll"` na końcu tablicy `names` i wartość `16` na końcu tablicy `types`. Jeśli wpis już istnieje, zachowaj go. Obie tablice muszą mieć tę samą długość.
5. W `RuntimeInitializeOnLoads.json` dopisz poniższy obiekt do tablicy `root`, jeśli moduł nie ma jeszcze takiego wpisu.

   ```json
   {
     "assemblyName": "CloverPit.Polish",
     "nameSpace": "CloverPit.Polish",
     "className": "Locale",
     "methodName": "Initialize",
     "loadTypes": 1,
     "isUnityClass": false
   }
   ```

6. Zachowaj wpisy innych modułów. Uruchom grę ze Steam i wybierz **Polski**.

## Odinstalowanie

Przełącz grę na inny język i ją zamknij. Usuń wpis `CloverPit.Polish.dll` z tablicy `names`, element z tego samego indeksu w `types` oraz obiekt inicjalizacji `CloverPit.Polish` z tablicy `root`. Na koniec usuń pliki spolszczenia z powyższej tabeli. Pozostałe wpisy zachowaj w bieżącej kolejności, także gdy używasz CloverPit UA.

Aby wyłączyć samą naklejkę, zamknij grę i usuń `CloverPit_Data/CloverPit-PL-chaos.png`.
