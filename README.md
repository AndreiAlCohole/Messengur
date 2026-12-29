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

- Na lewym końcu paska są rozmowy, pinezka i ustawienia. Przeciągnij wolne miejsce, aby przenieść okno. Dwuklik zmienia maksymalizację.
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

## Aktualizacje aplikacji od wersji 1.2

W **Ustawieniach** możesz wyłączyć **Automatyczne aktualizacje z GitHub** i kliknąć **Zapisz**. Wyłączenie zatrzymuje automatyczne sprawdzanie, przerywa bieżące pobieranie w tle i usuwa oczekującą aktualizację z pamięci. Przycisk **Sprawdź teraz** działa także przy wyłączonej automatyce i pobiera nowszą wersję, jeśli jest dostępna.

Domyślnie program sprawdza aktualizacje przy starcie i co 6 godzin. Po pobraniu wybierz **Zakończ** z menu przy zegarze. Poczekaj kilka sekund i uruchom messengur.exe ponownie. Zamknięcie krzyżykiem tylko ukrywa okno. Folder musi umożliwiać zapis. W razie problemu możesz po zamknięciu programu przywrócić plik messengur.exe.previous pod nazwą messengur.exe.

Źródłem plików update.txt i messengur.exe jest gałąź main w [AndreiAlCohole/Messengur](https://github.com/AndreiAlCohole/Messengur). Aktualizator sprawdza SHA-256 i wersję pliku. Suma pochodzi z tego samego repozytorium i nie stanowi niezależnego podpisu wydawcy. Włączaj automatyczne aktualizacje wyłącznie, jeśli ufasz osobom z prawem zapisu do main. Aktualizowany jest tylko główny EXE. Biblioteki i widżet wymienia się osobno.

Przy wydaniu nowej wersji zwiększ AssemblyVersion i AssemblyFileVersion w src/Updates.cs, skompiluj aplikację i wpisz do update.txt czteroczęściową wersję oraz małymi literami SHA-256 gotowego EXE, rozdzielone pojedynczą spacją. Opublikuj oba pliki w jednym commicie.

## Opcjonalne widżety Win+W • wersja eksperymentalna

Obie karty od wersji 1.3 korzystają z dużego rozmiaru. Przypnij jedną z nich. Pole odpowiedzi i odczyt widocznego tekstu zależą od wersji panelu Windows i układu strony Meta. Funkcja wymaga uruchomionej aplikacji z tego samego katalogu. Nie trzeba logować się drugi raz.

**Aktualizacja z 1.2**. Odepnij poprzedni widżet. Uruchom widget/remove.cmd ze starego folderu. Zamknij aplikację przez menu obok zegara i rozpakuj wersję 1.3 do nowego folderu. Jeśli korzystasz z autostartu, wyłącz go w starej wersji i włącz ponownie w nowej. Aktualizacja samego EXE nie wymienia komponentu Win+W.

**Korzystanie**. W ustawieniach włącz „Rozmowa w Win+W • podgląd i odpowiedzi” i zapisz. Otwórz wybrany czat w messengur, potem możesz ukryć okno. W panelu naciśnij Odśwież. Zobaczysz do czterech ostatnich widocznych fragmentów tekstowych. „Czaty” otwiera okno wyboru rozmowy. Sprawdź nagłówek przed wysłaniem. Wpisz do 500 znaków i naciśnij Wyślij. Jeśli Windows przekazuje przycisk bez pola tekstowego, wybierz Wyślij, aby wywołać osobne małe okno odpowiedzi. Jeśli aplikacja nie znajdzie przycisku na stronie, sprawdź szkic w Messengerze. Przed ponowną próbą sprawdź historię.

**Prywatność**. Osoby widzące Twój panel Win+W mogą czytać podgląd i pisać z Twojego konta. Aplikacja komunikuje się lokalnie z widżetem, bez przenoszenia danych logowania. Windows może zachować ostatnią kartę. Aby schować podgląd, wyłącz funkcję, zapisz, odśwież kartę i odepnij ją. Odświeżenie zastępuje także niezapisany tekst w widżecie.

1. Wymagany jest Windows 11 x64 od kompilacji 22621 z działającym panelem widżetów, [środowisko .NET 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0) oraz [Windows App Runtime 1.6 x64](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads-archive). W przypadku kompilacji z GitHuba zainstaluj SDK .NET 8 x64. W paczce z gotowymi plikami widżetu wystarcza runtime .NET.
2. To lokalna rejestracja deweloperska bez podpisu MSIX. Wymaga trybu dewelopera Windows. Jeśli nie korzystasz z tego trybu, możesz pominąć dodatek. Skrypt nie zmienia ustawień bezpieczeństwa.
3. Rozpakuj całość w stałym folderze użytkownika. Uruchom widget/install.cmd. Skrypt w razie potrzeby kompiluje dodatek z NuGet i rejestruje manifest dla bieżącego użytkownika. Nie przenoś folderu po rejestracji.
4. Naciśnij **Win+W**, otwórz wybór widżetów, znajdź **messengur • Rozmowy** i przypnij kartę. Jeśli widżet się nie pojawi, sprawdź komunikaty skryptu i wersję Windows Web Experience Pack.
5. Przed przeniesieniem lub usunięciem folderu uruchom widget/remove.cmd. Polecenie wyrejestruje tylko pakiet AndreiAlCohole.MessengurWidget.

Kompilację komponentu sprawdzono dla win-x64. Rejestracja, widok Facebooka, wysyłanie wiadomości, automatyczna podmiana EXE i synchronizacja motywu wymagają testu na Windows 11.

## Rozwiązywanie problemów w wersji 1.2.2

- **Błąd String.Split podczas sprawdzania aktualizacji**. Zamknij poprzednią wersję przez „Zakończ” obok zegara i ręcznie zastąp messengur.exe plikiem z wersji 1.2.2. Po uruchomieniu wybierz „Sprawdź teraz”.
- **Błąd 0x80073CFF podczas rejestracji widżetu**. Windows blokuje lokalną rejestrację niepodpisanego pakietu. Jeśli chcesz zainstalować dodatek na własnym komputerze, uruchom widget/install.cmd i wybierz T, aby otworzyć ustawienia Windows. Wyszukaj „Tryb dewelopera”, włącz go i ponów rejestrację. Skrypt nie zmienia zasad systemu. Jeśli ustawienie jest zablokowane przez organizację, skontaktuj się z administratorem. Do korzystania z samego komunikatora możesz pominąć ten krok.
