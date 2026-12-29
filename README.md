![Auxel](logo/baner.svg)

# Auxel

[English](#english) · [Polski](#polski) · [Deutsch](#deutsch) · [Español](#español) · [日本語](#日本語)

### English

**Best with our own screen firmware.** Auxel is built mainly for its own firmware, which replaces the factory one on the **CH552T chip (WCH)** with the **ILI9488 display controller**. The factory firmware works too, but animations will be less smooth, because it takes in the image much more slowly:

| | Factory firmware | Auxel firmware |
|---|---|---|
| Speed | 125–187 KB/s | about 700 KB/s |
| Whole theme on the screen | about 1.6–2.5 s | about 0.4 s |

*Measured on one screen. Factory speed depends on the USB port. Auxel compresses the image, so detailed photos take longer, up to about 1.4 s.*

**Auxel guides you through the replacement, but it is at your own risk and cannot be undone.** [Read this first](firmware/README.md).

**Same screen, but a different chip or controller? Do not flash it yet.** [Send us sharp, well-lit photos](https://github.com/daudr94/auxel-smart-screen/issues/new) of the whole board, front and back, and wait for a reply.

### Polski

**Najlepiej działa z naszym programem ekranu.** Auxel powstaje głównie z myślą o nim. Zastępuje on program fabryczny w **układzie CH552T (WCH)** ze **sterownikiem wyświetlacza ILI9488**. Na programie fabrycznym Auxel też działa, ale animacje będą mniej płynne, bo ekran znacznie wolniej przyjmuje obraz:

| | Program fabryczny | Program Auxela |
|---|---|---|
| Prędkość | 125–187 KB/s | około 700 KB/s |
| Cały motyw na ekranie | około 1,6–2,5 s | około 0,4 s |

*Pomiar na jednym ekranie. Prędkość fabryczna zależy od gniazda USB. Auxel kompresuje obraz, więc szczegółowe zdjęcia trwają dłużej, do około 1,4 s.*

**Auxel poprowadzi Cię przez podmianę, ale robisz to na własne ryzyko i nie da się jej cofnąć.** [Najpierw przeczytaj instrukcję](firmware/README.pl.md).

**Masz taki sam ekran, ale z innym układem lub sterownikiem? Jeszcze nic nie wgrywaj.** [Wyślij nam ostre zdjęcia](https://github.com/daudr94/auxel-smart-screen/issues/new) całej płytki z przodu i z tyłu, w dobrym świetle, i poczekaj na odpowiedź.

---

*Auxiliary + pixel.* A Windows 11 app for Turing Smart Screen and similar small USB screens. It shows hardware load and temperatures, clock, weather, calendar, music, photos and new messages from Messenger, WhatsApp, Telegram, WeChat, QQ, Signal, LINE, Teams, Slack and Discord. Themes are arranged with the mouse in a built-in editor. Languages: English, Deutsch, Español, 日本語, 中文, Polski.

![Auxel window](obrazy/window.png)

![Auxel themes on wide, tall and round screens](obrazy/ekrany.png)

**Supported screens.** Auxel recognizes the screen by itself, and themes adapt to its proportions. Built-in themes have dedicated layouts for wide, tall and round screens. If it does not, choose the model or enter its size in Settings, on the Screen page. The screen keeps its factory firmware.

| Screen | Sizes | Status |
|---|---|---|
| Turing Smart Screen 3.5" | 480×320 | tested on a real screen |
| Newer Turing / TURZX (USB, no COM port) | 1.6", 2.1", 2.8", 4.6", 5.2", 8", 8.8", 9.2", 12.3" | working version |
| Older large Turing (COM port) | 2.1", 5", 8", 8.8" | working version |
| XuanFang 3.5", Kipye Qiye 3.5", WeAct FS V1 3.5" | 480×320 | working version |
| UsbPCMonitor | 5", 7" | working version |

"Working version" means it was tested only on simulated screens. [Tell us](https://github.com/daudr94/auxel-smart-screen/issues) how yours works and paste the report from Settings, Diagnostics. Auxel's own firmware is only for the 3.5" Turing: **do not flash it to any other screen**.

The default Auxel set turns the logo into the gauge: its three parallel paths carry the readings and frame the content. Six themes switch by game, message, music, time of day and rotation. Open the set and press Demo to see them all:

![Auxel set](obrazy/auxel.png)

The same six in the Neon style:

![Neon city theme](obrazy/neon.png)

**Pixels** looks like an old handheld console in four shades of one colour, and a small creature lives in it. It runs faster as the load grows, sweats when the graphics card is hot, dances to music, waves at new messages and sleeps at night. The landscape follows your local weather. You can put the creature in your own theme and choose what it reacts to:

![Pixels set](obrazy/piksele.png)

**City** turns your computer into a town. Three districts light their windows with the processor, graphics card and memory load, and turn red under heavy load. The sky follows the time of day and your local weather. In a game you drive a motorway that gets busier with the graphics card, music lights up the towers floor by floor, and messages arrive as neon signs:

![City set](obrazy/miasto.png)

**Space** puts you in the cockpit of a worn cargo ship. A planet outside the window turns with the time of day and carries your local weather, and the hull glows red when the graphics card overheats. In a game the ship jumps faster than light, and the stars stretch with the graphics card load. Music plays on a stage in a desert bar, the forecast floats above a hologram table, and messages appear as holograms:

![Space set](obrazy/kosmos.png)

Four more ready-made sets, each with six themes and four colour variants: Glass, Terminal, Synthwave and Gauges:

![Glass, Terminal, Synthwave and Gauges](obrazy/zestawy.png)

**Custom shapes**: pick a ready-made one (star, arrow, hexagon, shield and more) or draw your own by dragging its points in the preview. Add points anywhere on an edge or cut a side in half, round any corner, and use colours, outline, transparency and animations as with any other element:

![Custom shapes](obrazy/figury.png)

**Drawing**: draw shapes and lines freehand or point by point, rotate and mirror anything, zoom the preview, crop pictures, and fill shapes with comic patterns such as dots, hatching, rays and speed lines.

**Editing comfort**: double-click text to edit it in place, drop or paste images straight into the preview, copy by dragging with Alt, snap to equal gaps or a grid, and rotate several elements at once. Shapes and pictures can have a shadow or a glow, pictures can be recolored to match the theme, and text has letter spacing and line breaks. The ? button lists all shortcuts.

**Masks**: put any element inside a shape, cut a shape out of it, or keep only the overlap. Several masks can be combined on one element, an eraser shape removes everything below it, and edges can be soft:

![Masks](obrazy/maski.png)

**Layers**: a real layer list with previews. Expand blocks, drag rows to reorder or regroup them, drop a shape on an element to mask it, and double-click to rename. Both side columns can be resized:

![Layers](obrazy/layers.png)

**Motion and style.** Every element has its own settings: smooth values, rolling or flip digits, pulsing warnings, running light, glint, breathing, typewriter and decrypt text, gradients, shadow, outline, colours from the album cover, theme entrance and conditions for when it is visible. There is also a gauge with a needle, charts with up to three lines and an audio spectrum. Settings let you limit or turn off animations, dim the screen at night, blank it when you are away, add your own readings from a file or URL, save history to CSV and make a backup.

**Screen care.** Match the screen colours to your monitor step by step, for example when red looks pink. A panel refresh and a slow pixel shift help against traces of earlier images. Both work with the factory firmware.

**Music, not videos.** YouTube Music and other players show up on the screen, while YouTube videos, Shorts and Twitch in the browser are ignored. You can change this in Settings and correct a wrong guess with one click. YouTube Music can report the wrong song time; Auxel corrects the position by itself. Looking up the song length in Apple's catalogue is optional and off by default, because it sends the title and artist.

**Messages.** Pick your messaging apps in Settings and drag them into order; every theme shows the first three. Auxel reads Windows notifications and never shows or saves message text. For Messenger there is also an option that checks unread chats on Facebook in the background, using the WebView2 engine built into Windows 11. You sign in on Facebook's own page, Auxel does not read the password, and one button signs you out and deletes the data.

**Make your own.** The theme wizard builds a theme from a style, an orientation and the things you want to show. The block library holds 127 ready-made parts taken from the built-in themes; a block takes on your theme's colours and is made of ordinary elements, so you can change every part. Save your own blocks and palettes, and share blocks as files. Every built-in theme has a landscape and a portrait layout, and both are kept separately.

**Install:** download `Auxel-….exe` from the [aktualizacja](aktualizacja) folder (`Ekranik-….exe` is only a bridge from older versions), close the vendor's app, and run the file. Windows may warn about an unknown publisher because the app has no paid signature. Later versions are found by the app, which asks before installing them.

**Optional: faster screen firmware.** Auxel works with the factory firmware. For boards with the CH552T chip there is also our own firmware, which changes themes in a fraction of a second. It permanently replaces the factory one and you install it at your own risk: [read the guide first](firmware/README.md).

Translations are in the [jezyki](jezyki) folder: `jezyki.tsv` (English, Chinese) and one file for each other language. Corrections from native speakers are welcome.

---

Auxel recognizes games installed from Steam, Epic Games, GOG, Ubisoft and Xbox, and can show the FPS of the game you are playing. Frames are counted by the bundled, unmodified [PresentMon](https://github.com/GameTechDev/PresentMon) from Intel (MIT).

A welcome screen appears when Auxel starts and a goodbye screen when it exits or the PC shuts down. Every style has its own animated pair, and Auxel picks the one that matches the theme on the screen. You can also link any pair, built-in or your own, to a single theme, a whole set or everything: on the Theme tab under Start and exit, in the set window, or in the panel of the welcome theme itself. They are ordinary themes in the Start and exit folder, so every part can be edited.

![Start and exit screens](obrazy/start.png)

## Deutsch

Auxel ist ein Programm für Windows 11 und Turing Smart Screens von 1,6 bis 12,3 Zoll sowie ähnliche USB-Bildschirme. Es zeigt Auslastung und Temperaturen, Uhr, Wetter, Kalender, Musik, Fotos und neue Nachrichten. Designs gestaltest du mit der Maus im eingebauten Editor. Lade `Auxel-….exe` mit der höchsten Nummer aus dem Ordner `aktualizacja`, starte es und wähle oben rechts neben „Settings“ die Sprache Deutsch.

## Español

Auxel es un programa para Windows 11 y las pantallas Turing Smart Screen de 1,6 a 12,3 pulgadas y otras pantallas USB parecidas. Muestra la carga y las temperaturas, la hora, el tiempo, el calendario, la música, las fotos y los mensajes nuevos. Los temas se diseñan con el ratón en el editor incluido. Descarga `Auxel-….exe` con el número más alto de la carpeta `aktualizacja`, ábrelo y elige Español arriba a la derecha, junto a «Settings».

## 日本語

Auxelは、1.6～12.3インチのTuring Smart Screenと類似のUSB画面用のWindows 11アプリです。負荷と温度、時計、天気、カレンダー、音楽、写真、新着メッセージを表示します。テーマは内蔵エディターでマウスを使って作れます。`aktualizacja` フォルダーから番号が最も大きい `Auxel-….exe` をダウンロードして起動し、右上の「Settings」の横で日本語を選んでください。

## Po polsku

Program na Windows 11 do ekranów Turing Smart Screen i podobnych małych ekranów USB. Pokazuje obciążenie i temperatury podzespołów, zegar, pogodę, kalendarz, muzykę, zdjęcia oraz nowe wiadomości z Messengera, WhatsAppa, Telegrama, WeChata, QQ, Signala, LINE, Teams, Slacka i Discorda. Motywy układa się myszą w edytorze.

![Okno programu](obrazy/okno.png)

![Motywy](obrazy/motywy.png)

![Motywy Auxela na ekranach szerokich, wysokich i okrągłych](obrazy/ekrany.png)

**Obsługiwane ekrany.** Auxel sam rozpoznaje ekran, a motywy układają się pod jego proporcje. Gotowe motywy mają osobne układy dla ekranów szerokich, wysokich i okrągłych. Gdy go nie rozpozna, wybierz model albo podaj wymiary w Ustawieniach, na stronie Ekran. Ekran działa dalej na programie producenta.

| Ekran | Rozmiary | Stan |
|---|---|---|
| Turing Smart Screen 3,5" | 480×320 | sprawdzony na prawdziwym ekranie |
| Nowsze Turing / TURZX (USB, bez portu COM) | 1,6", 2,1", 2,8", 4,6", 5,2", 8", 8,8", 9,2", 12,3" | wersja robocza |
| Starsze duże Turing (port COM) | 2,1", 5", 8", 8,8" | wersja robocza |
| XuanFang 3,5", Kipye Qiye 3,5", WeAct FS V1 3,5" | 480×320 | wersja robocza |
| UsbPCMonitor | 5", 7" | wersja robocza |

„Wersja robocza” znaczy, że sprawdziliśmy ją tylko na symulowanych ekranach. [Napisz](https://github.com/daudr94/auxel-smart-screen/issues), jak działa u Ciebie, i wklej raport z Ustawień, ze strony Diagnostyka. Nasz program ekranu jest tylko dla Turinga 3,5": **nie wgrywaj go do żadnego innego ekranu**.

Domyślny zestaw Auxel używa znaku programu jako wskaźnika: trzy równoległe ścieżki pokazują odczyty i otaczają treść. Taką ścieżkę wstawisz też do własnego motywu.

![Zestaw Auxel](obrazy/auxel.png)

Oprócz niego jest zestaw Neon i cztery kolejne: Szkło, Terminal, Synthwave i Zegary. Każdy ma sześć motywów i cztery warianty kolorów.

![Szkło, Terminal, Synthwave i Zegary](obrazy/zestawy.png)

**Piksele** wyglądają jak stara konsola w czterech odcieniach jednego koloru, a na ekranie mieszka stworek. Biegnie tym szybciej, im większe obciążenie, poci się, gdy karta graficzna jest gorąca, tańczy do muzyki, macha przy nowej wiadomości i śpi w nocy. Krajobraz zmienia się z pogodą. Stworka wstawisz też do własnego motywu i wybierzesz, na co reaguje.

![Piksele](obrazy/piksele.png)

**Miasto** pokazuje komputer jako żywą panoramę. Trzy dzielnice zapalają okna wraz z obciążeniem procesora, karty graficznej i pamięci, a przy przeciążeniu świecą na czerwono. Niebo idzie za porą dnia i pogodą. W grze widać autostradę, na której ruch gęstnieje z obciążeniem karty, muzyka zapala wieżowce piętro po piętrze, a wiadomości to neonowe szyldy.

![Miasto](obrazy/miasto.png)

**Kosmos** sadza Cię w kokpicie wysłużonego frachtowca. Planeta za oknem obraca się z porą dnia i ma pogodę z Twojej okolicy, a gdy karta graficzna się przegrzewa, kadłub świeci na czerwono. W grze statek skacze szybciej niż światło, a gwiazdy wydłużają się wraz z obciążeniem karty. Muzyka gra na scenie w pustynnym barze, prognoza unosi się nad stołem z hologramem, a wiadomości pojawiają się jako hologramy.

![Kosmos](obrazy/kosmos.png)

**Własne figury**: wybierz gotowy kształt (gwiazda, strzałka, sześciokąt, tarcza i inne) albo narysuj swój, przeciągając punkty na podglądzie. Dodasz punkt w dowolnym miejscu krawędzi, podzielisz bok na pół, zaokrąglisz dowolny róg, a kolory, obrys, przezroczystość i animacje działają jak w innych elementach.

![Własne figury](obrazy/figury.png)

**Rysowanie**: narysuj figurę lub linię odręcznie albo punkt po punkcie, obróć i odbij dowolny element, przybliż podgląd, przytnij obraz i wypełnij kształt komiksowym wzorem: kropkami, kreskami, promieniami lub smugami.

**Wygoda**: dwuklik w napis poprawia go na miejscu, obrazy upuszczasz lub wklejasz prosto na podgląd, przeciąganie z Altem robi kopię, elementy przyciągają się do równych odstępów albo siatki, a kilka naraz można obrócić. Kształty i obrazy mogą mieć cień lub poświatę, obraz przebarwisz pod motyw, a napisy mają odstęp między literami i własne wiersze. Przycisk ? pokazuje wszystkie skróty.

**Maski**: schowaj dowolny element w figurze, wytnij z niego kształt albo zostaw samą część wspólną. Na jednym elemencie połączysz kilka masek, figura-gumka kasuje wszystko pod spodem, a krawędź może być miękka.

![Maski](obrazy/maski.png)

**Warstwy**: prawdziwa lista warstw z miniaturami. Rozwijasz klocki, przeciągasz wiersze, żeby zmienić kolejność lub grupę, upuszczasz figurę na element, żeby go zmaskować, a dwuklikiem zmieniasz nazwę. Obie boczne kolumny można rozciągać.

![Warstwy](obrazy/warstwy.png)

**Wiadomości.** W Ustawieniach wybierasz komunikatory i przeciągasz je w swojej kolejności, a trzy pierwsze pokazują się w każdym motywie. Auxel czyta powiadomienia Windows, nie pokazuje i nie zapisuje treści. Messenger ma też opcję, która sprawdza nieprzeczytane rozmowy na Facebooku w tle, w silniku WebView2 wbudowanym w Windows 11. Logujesz się na stronie Facebooka, Auxel nie odczytuje hasła, a jeden przycisk wylogowuje i usuwa dane.

## Instalacja

1. Pobierz plik `Auxel-….exe` (`Ekranik-….exe` to tylko przejście ze starszych wersji) z folderu [aktualizacja](aktualizacja).
2. Zamknij program producenta ekranu, bo port może zajmować tylko jeden program.
3. Uruchom pobrany plik. Windows może ostrzec przed nieznanym wydawcą, bo program nie ma płatnego podpisu cyfrowego.

Kolejne wersje program znajduje sam i pyta, czy je zainstalować. Szczegóły są w pliku [CZYTAJ.txt](CZYTAJ.txt).

## Własny program ekranu (nieobowiązkowy)

Auxel działa z fabrycznym programem ekranu. Dla płytek z układem CH552T jest też nasz program, który zmienia motywy w ułamku sekundy. Zastępuje fabryczny na stałe i wgrywasz go na własne ryzyko: [najpierw przeczytaj instrukcję](firmware/README.pl.md).

## Budowanie

Linux z Monem 6.8 (`apt install mono-complete`):

```
./build.sh
```

## Nowa wersja

1. Zmień numer `AssemblyVersion` w `src/Main.cs` i uruchom `./build.sh`.
2. Uruchom `./wydaj.sh . "Co się zmieniło" "What changed" "更新内容" "Was ist neu" "Novedades" "変更点"`.
3. Wyślij zmiany na gałąź `main`. Programy użytkowników sprawdzają `aktualizacja/auxel.json` co 12 godzin.

## Dawna nazwa

Do wersji 1.29 program nazywał się Ekranik. Od 2.0 ustawienia, motywy i start z Windows przenoszą się same, a stary folder `%AppData%\Ekranik` zostaje jako kopia. Pliki `aktualizacja/wersja.json` i `aktualizacja/Ekranik-2.0.0.0.exe` muszą zostać w repozytorium, bo korzystają z nich wersje 1.x.

## Licencje

Kod: GPL-3.0 (plik `LICENSE`). Biblioteki, czcionki, emoji i sterownik mają własne licencje, opisane w `LICENCJE.txt`. Protokoły ekranów innych niż Turing 3,5" pochodzą z projektów [turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) i [libre-panel](https://github.com/syntensa/libre-panel) (oba GPL-3.0). Emoji: Twemoji, CC BY 4.0.
