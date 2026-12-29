# messengur

Nieoficjalne okno rozmów Facebook Messenger dla Windows 10 i 11 x64.
Program korzysta z https://www.facebook.com/messages/ przez Microsoft Edge WebView2.

## Uruchomienie

Zamknij poprzednią wersję, klikając prawym przyciskiem ikonę obok zegara i wybierając „Zakończ”.
Rozpakuj cały folder w stałym miejscu. Otwórz messengur.exe i pozostaw obok niego trzy biblioteki DLL.
Wymagane są .NET Framework 4.8 i [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).
Program jest niepodpisany. Używa profilu WebView2 w %LOCALAPPDATA%\DeskChat\Profile dla zgodności z poprzednią wersją.
Ukrycie okna nie wylogowuje z konta.

## Obsługa

- Na lewym końcu paska są rozmowy, pinezka, ustawienia, automatyczne ukrywanie i pływająca ikona. Przeciągnij wolne miejsce, aby przenieść okno. Dwuklik zmienia maksymalizację.
- Przycisk obok ustawień ukrywa czat po kliknięciu poza oknem. Kolejny przycisk włącza lub wyłącza pływającą ikonę. Przekreślone kółko oznacza, że dymek nie pojawi się także przy automatycznym ukrywaniu. Ten wybór jest wspólny z ustawieniami i zostaje zapisany po restarcie.
- Ctrl + Alt + M pokazuje lub ukrywa okno. W ustawieniach wybierz zestaw modyfikatorów oraz literę, cyfrę lub F1–F11. Kliknij Zapisz. Zajęty skrót nie zastąpi aktywnego.
- X ukrywa okno. Kliknij ikonę przy zegarze, żeby je przywrócić. W menu pod prawym przyciskiem znajdziesz Ustawienia i Zakończ.
- Pływająca ikona pojawia się po ukryciu lub zminimalizowaniu okna, jeśli ją włączysz. Przeciągnij ją w dowolne miejsce i kliknij, aby otworzyć rozmowy.
- Autostart jest domyślnie wyłączony. Po włączeniu aplikacja zapisuje wpis messengur w HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Wyłącz go przed usunięciem lub przeniesieniem programu.
- Skala domyślna wynosi 90%. W razie problemów z układem strony wyłącz „Tylko czaty” i ustaw 100%. Puste miejsce między początkiem krótkiej rozmowy a wiadomościami zależy od strony Meta.
- Okna wyskakujące mogą otwierać się w przeglądarce. Testy wyglądu wykonano na przykładowym układzie. Interfejs Windows i działanie na koncie wymagają weryfikacji.

## Kompilacja

Uruchom build.cmd w systemie Windows z .NET Framework 4.8. Kod C# i osadzony skrypt znajdują się w src.
Biblioteki Microsoft.Web.WebView2 1.0.2903.40 pochodzą z NuGet. LICENSE.txt oraz NOTICE.txt dotyczą tych bibliotek.

## Motyw

W ustawieniach wybierz **Motyw** i kliknij **Zapisz**. Domyślna opcja **Zgodny z Windows** śledzi tryb kolorów aplikacji bieżącego użytkownika co 2 sekundy. Opcje **Jasny** i **Ciemny OLED** wymuszają wygląd niezależnie od systemu. Tryb OLED ustawia tło okna i głównych obszarów rozmowy na #000000. Przyciski, pole pisania i dymki zachowują kontrast. Niektóre elementy witryny mogą nadal używać kolorów Meta.

## Aktualizacja całego pakietu od wersji 1.4

**Przejście z 1.2.2 lub 1.3** odbywa się w dwóch etapach. Kliknij „Sprawdź teraz”, zaczekaj na pobranie EXE i wybierz „Zakończ” w menu obok zegara. Uruchom program ponownie. Wersja 1.4 rozpozna brak plików pakietu. Po pobraniu kliknij „Sprawdź teraz” i potwierdź restart. Jeśli automatyka jest wyłączona, kliknięcie rozpocznie pobieranie. Możesz też od razu zainstalować pełne wydanie z ZIP-a.

**Kolejne aktualizacje** obejmują messengur.exe, trzy biblioteki WebView2, dostawcę widżetu Win+W z jego zależnościami, zasoby oraz skrypty instalacji i diagnostyki. Instalator podmienia tylko zmienione pliki. Zachowuje lokalny profil i preferencje. Nie zmienia kodu źródłowego, trybu dewelopera ani systemowych instalacji .NET, Edge i Windows App Runtime.

**Automatyczne aktualizacje z GitHub** są domyślnie włączone. Sprawdzanie odbywa się po uruchomieniu i co sześć godzin. W ustawieniach można wyłączyć tę opcję i zapisać zmiany, aby anulować pobieranie w tle i odrzucić oczekujący pakiet. Przycisk **Sprawdź teraz** działa niezależnie od automatyki. Po pobraniu wybierz „Tak” dla natychmiastowego restartu albo „Nie” dla instalacji przy zakończeniu. Krzyżyk tylko chowa okno.

**Win+W**. Jeśli dodatek jest zarejestrowany z bieżącego katalogu i jego pliki się zmieniły, aktualizator zatrzyma proces tego dodatku i ponowi rejestrację. Niezarejestrowany dodatek pozostaje opcjonalny. Instalację z innego folderu trzeba przenieść ręcznie. Aby korzystać z Win+W po raz pierwszy, uruchom widget/install.cmd.

**Weryfikacja i odzyskiwanie**. Źródłem pakietu jest gałąź main w [AndreiAlCohole/Messengur](https://github.com/AndreiAlCohole/Messengur). Suma SHA-256 z tego samego repozytorium chroni przed niekompletnym pobraniem, a autentyczność zależy od kontroli dostępu do repozytorium. Pliki nie mają niezależnego podpisu wydawcy. W razie niezgodności spróbuj ponownie później. Aktualizator działa w katalogu z prawem zapisu i nie wymaga uruchamiania jako administrator. Przy błędzie podmiany lub rejestracji podejmuje próbę przywrócenia plików. Po udanej podmianie zachowuje poprzednie wersje zmienionych plików w folderze messengur-backup-… . W razie problemu z widżetem użyj widget/WinW.cmd.

### Publikowanie wydania

Zwiększ obie wersje zestawu w src/Updates.cs. Przy zmianach dostawcy zaktualizuj również wersję Identity w widget/package/AppxManifest.xml. Uruchom build.cmd, opublikuj projekt widżetu przez dotnet publish widget/MessengurWidget.csproj -c Release -o widget/package i wykonaj python pack.py. Opublikuj w jednym commicie folder distribution, update.txt, messengur.exe oraz zmieniony kod i zasoby. Nie edytuj ręcznie części pakietu.

## Opcjonalne widżety Win+W • wersja eksperymentalna

Obie karty od wersji 1.3 korzystają z dużego rozmiaru. Przypnij jedną z nich. Odczyt tekstu i rozpoznawanie autora zależą od wersji panelu Windows i układu strony Meta. Funkcja wymaga uruchomionej aplikacji z tego samego katalogu. Nie trzeba logować się drugi raz.

**Ręczna zmiana folderu**. Odepnij poprzedni widżet. Uruchom widget/remove.cmd ze starego folderu. Zamknij aplikację przez menu obok zegara i rozpakuj nowe wydanie do nowego folderu. Jeśli korzystasz z autostartu, wyłącz go w starej wersji i włącz ponownie w nowej. 

**Korzystanie**. Włącz „Rozmowa w Win+W • tylko podgląd” i zapisz. Otwórz czat w messengur, potem możesz ukryć okno. Kliknij Odśwież w panelu. Od wersji 1.4.5 karta pokazuje do dziewięciu krótkich wiadomości. Własne wiadomości rozpoznaje po etykietach i położeniu tekstu. Wyrównuje je do prawej i stosuje kolor akcentu panelu. „Czaty” otwiera aplikację.

**Okna**. Tylko pływająca ikona jest ukryta w Alt+Tab. Okno czatu jest dostępne w przełączniku i na pasku zadań. Użyj skrótu, ikony w zasobniku lub opcjonalnej pływającej ikony. Przygaszony symbol na czarnym tle zmienia położenie co minutę wewnątrz koła. Kropka na ikonie i w zasobniku sygnalizuje nieprzeczytane wiadomości wykryte na podstawie etykiet przy rozmowach. Od wersji 1.4.6 sam licznik w tytule strony nie włącza kropki.

**Prywatność**. Osoby widzące Twój panel Win+W mogą czytać podgląd. Aplikacja komunikuje się lokalnie z widżetem, bez przenoszenia danych logowania. Windows może zachować ostatnią kartę. Aby schować podgląd, wyłącz funkcję, zapisz, odśwież kartę i odepnij ją.

1. Wymagany jest Windows 11 x64 od kompilacji 22621 z działającym panelem widżetów, [środowisko .NET 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0) oraz [Windows App Runtime 1.6 x64](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads-archive). W przypadku kompilacji z GitHuba zainstaluj SDK .NET 8 x64. W paczce z gotowymi plikami widżetu wystarcza runtime .NET.
2. To lokalna rejestracja deweloperska bez podpisu MSIX. Wymaga trybu dewelopera Windows. Jeśli nie korzystasz z tego trybu, możesz pominąć dodatek. Skrypt nie zmienia ustawień bezpieczeństwa.
3. Rozpakuj całość w stałym folderze użytkownika. Uruchom widget/install.cmd. Skrypt w razie potrzeby kompiluje dodatek z NuGet i rejestruje manifest dla bieżącego użytkownika. Nie przenoś folderu po rejestracji.
4. Naciśnij **Win+W**, otwórz wybór widżetów, znajdź **messengur • Rozmowy** i przypnij kartę. Jeśli widżet się nie pojawi, sprawdź komunikaty skryptu i wersję Windows Web Experience Pack.
5. Przed przeniesieniem lub usunięciem folderu uruchom widget/remove.cmd. Polecenie wyrejestruje tylko pakiet AndreiAlCohole.MessengurWidget.

Kompilację komponentu sprawdzono dla win-x64. Rejestracja, widok Facebooka, automatyczna podmiana EXE i synchronizacja motywu wymagają testu na Windows 11.

## Rozwiązywanie problemów w wersji 1.2.2

- **Błąd String.Split podczas sprawdzania aktualizacji**. Zamknij poprzednią wersję przez „Zakończ” obok zegara i ręcznie zastąp messengur.exe plikiem z wersji 1.2.2. Po uruchomieniu wybierz „Sprawdź teraz”.
- **Błąd 0x80073CFF podczas rejestracji widżetu**. Windows blokuje lokalną rejestrację niepodpisanego pakietu. Jeśli chcesz zainstalować dodatek na własnym komputerze, uruchom widget/install.cmd i wybierz T, aby otworzyć ustawienia Windows. Wyszukaj „Tryb dewelopera”, włącz go i ponów rejestrację. Skrypt nie zmienia zasad systemu. Jeśli ustawienie jest zablokowane przez organizację, skontaktuj się z administratorem. Do korzystania z samego komunikatora możesz pominąć ten krok.


## Diagnostyka ładowania Win+W od wersji 1.4.1

Jeśli po aktualizacji widzisz błąd ładowania, uruchom messengur, wybierz czat i ponów ładowanie w Win+W. Uruchom widget/WinW.cmd z bieżącego katalogu. Sprawdź wersję pakietu i ostatnie wpisy dziennika. Rejestrację oraz odświeżenie panelu możesz pominąć klawiszem N. Dziennik w LocalState pakietu zawiera czas, etap, typ wyjątku i kod błędu bez treści rozmów. Wpis „card OK” oznacza przyjęcie aktualizacji przez API, a nie potwierdzenie wyświetlenia karty.
