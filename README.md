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
