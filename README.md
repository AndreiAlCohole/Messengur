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

## Opcjonalny widżet Win+W • wersja eksperymentalna

Karta „Otwórz rozmowy” uruchamia aplikację lub przywraca jej ukryte okno. Nie wyświetla wiadomości, liczników ani zdjęć. Za wygląd karty odpowiada panel Windows. Aplikacja działa również bez instalacji tego dodatku.

1. Wymagany jest Windows 11 x64 od kompilacji 22621 z działającym panelem widżetów, [środowisko .NET 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0) oraz [Windows App Runtime 1.6 x64](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads-archive). W przypadku kompilacji z GitHuba zainstaluj SDK .NET 8 x64. W paczce z gotowymi plikami widżetu wystarcza runtime .NET.
2. To lokalna rejestracja deweloperska bez podpisu MSIX. Wymaga trybu dewelopera Windows. Jeśli nie korzystasz z tego trybu, możesz pominąć dodatek. Skrypt nie zmienia ustawień bezpieczeństwa.
3. Rozpakuj całość w stałym folderze użytkownika. Uruchom widget/install.cmd. Skrypt w razie potrzeby kompiluje dodatek z NuGet i rejestruje manifest dla bieżącego użytkownika. Nie przenoś folderu po rejestracji.
4. Naciśnij **Win+W**, otwórz wybór widżetów, znajdź **messengur** i przypnij go. Jeśli widżet się nie pojawi, sprawdź komunikaty skryptu i wersję Windows Web Experience Pack.
5. Przed przeniesieniem lub usunięciem folderu uruchom widget/remove.cmd. Polecenie wyrejestruje tylko pakiet AndreiAlCohole.MessengurWidget.

Kompilację komponentu sprawdzono dla win-x64. Rejestracja COM, przycisk w panelu Win+W i synchronizacja motywu wymagają testu na Windows.
