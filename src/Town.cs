using System;
using System.Collections.Generic;
using System.Linq;

namespace Auxel
{
    /// Zestaw Miasto: okna, ruch uliczny i neony pokazują to, co dzieje się w komputerze, a niebo idzie za porą dnia i pogodą.
    public static partial class Builtin
    {
        const int City7 = 7; const string UB = "Barlow Condensed Bold", UN = "Barlow Condensed", UW = "#FF4D4D", US = "#D8D4E6"; static string U(int i) { return Families[City7][0][i]; }
        static Theme Block(string id, string name, bool tall) { return new Theme { Id = id, Name = name, Portrait = tall, Back = U(2), Palette = 1, Family = City7, Enter = 1, EnterMs = 420, EnterGap = 45, EnterOrder = 1 }; }
        static Element Town(int style, string src, int does, int warn = 0) { return new Element { Kind = Kind.City, Style = style, Source = src, Does = does, Warn = warn, Align = 1, Color = U(0), Color2 = U(1), Color3 = U(2), Color4 = U(3), WarnColor = UW, Enter = 1 }; }
        static Element Uv(string src, string font, string col, int al = 0, int warn = 0) { return With(V(0, 0, 9, 9, src, font, 20, col, al, warn, UW), e => { e.Shadow = 2; e.ShadowColor = "#B0000000"; }); }
        static Element Ut(string s, string font, string col, int al = 0) { return With(T(0, 0, 9, 9, s, font, 20, col, al), e => { e.Shadow = 2; e.ShadowColor = "#B0000000"; }); }
        static Element Usky(int day) { return new Element { Kind = Kind.WeatherIcon, Source = day.ToString(), Color = "#FFFFFF", Color2 = U(0), Rain = "#8FD0FF", Move = 5, MoveMs = 5000 }; }
        const int Rn = Renderer.CityWeather, Wa = Renderer.CityWater, Tr = Renderer.CityTraffic, Sw = Renderer.CitySweep;

        public static Theme Metro(string id, bool tall)
        {
            switch (id)
            {
                case "miasto": return TownMain(tall); case "miasto-gra": return TownGame(tall); case "miasto-muzyka": return TownMusic(tall); case "miasto-pogoda": return TownWeather(tall); case "miasto-wiadomosc": return TownMessages(tall); case "miasto-noc": return TownNight(tall);
                case "start-miasto": return TownGreet(false, tall); case "koniec-miasto": return TownGreet(true, tall); default: return null;
            }
        }
        static IEnumerable<Theme> Metros() { return new[] { "miasto", "miasto-gra", "miasto-muzyka", "miasto-pogoda", "miasto-wiadomosc", "miasto-noc" }.Select(x => Metro(x, false)); }

        static Theme TownMain(bool tall)
        {
            var t = Block("miasto", "Miasto", tall); var i = t.Items;
            i.Add(At(tall, With(Town(0, Load3[0], Rn | Wa | Tr, 95), e => { e.Source2 = Load3[1]; e.Source3 = Load3[2]; }), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, Uv("time", UB, "#FFFFFF"), 14, 2, 230, 76, 80, 14, 6, 200, 84, 88), e => { e.Digits = 1; e.DigitMs = 500; })); i.Add(At(tall, Uv("datelong", UN, US), 16, 78, 230, 26, 22, 16, 90, 288, 28, 23));
            i.Add(At(tall, Usky(0), 340, 10, 60, 60, 0, 232, 14, 66, 66, 0)); i.Add(At(tall, Uv("weather.temp", UB, "#FFFFFF", tall ? 2 : 0), 406, 14, 70, 50, 44, 218, 84, 84, 40, 36));
            for (int k = 0; k < 3; k++)
            {
                int x = 16 + k * 158, X = 12 + k * 102, g = k + 1; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Ut(Name3[k], UB, U(0)), x, 244, 60, 24, 21, X, 366, 60, 26, 22)); add(With(At(tall, Uv(Load3[k], UB, "#FFFFFF", 0, 95), x, 264, 86, 50, 46, X, 390, 92, 48, 42), e => { e.Digits = 1; e.Smooth = 400; })); add(At(tall, Uv(Sub3[k], UN, US, tall ? 0 : 2, k < 2 ? 85 : 0), x + 78, 278, 58, 30, 23, X, 440, 92, 28, 24));
            }
            return t;
        }

        static Theme TownGame(bool tall)
        {
            var t = Block("miasto-gra", "Miasto: gra", tall); var i = t.Items; string[] n = { "GPU", "CPU", "VRAM" }, l = { "gpu.load", "cpu.load", "gpu.vram" }, d = { "gpu.temp", "cpu.temp", "gpu.vramgb" };
            i.Add(At(tall, Town(1, "gpu.load", Rn), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, Uv("fps.now", UB, "#FFFFFF"), 14, -2, 220, 104, 116, 14, 2, 210, 120, 130), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(At(tall, Ut("FPS", UB, U(0), 2), 386, 44, 82, 34, 30, 236, 62, 72, 36, 32));
            i.Add(At(tall, Uv("time", UB, "#FFFFFF", 2), 386, 8, 82, 36, 32, 228, 16, 80, 38, 34)); i.Add(With(At(tall, Uv("fps.low", UB, "#FFFFFF", tall ? 0 : 2), 424, 78, 44, 28, 23, 88, 120, 60, 30, 24), e => e.Unit = false)); i.Add(At(tall, Ut("1% low", UN, US, tall ? 0 : 2), 320, 78, 100, 28, 23, 18, 120, 70, 30, 24));
            i.Add(At(tall, new Element { Kind = Kind.Panel, Color = "#C0" + U(2).Substring(1), Radius = 14 }, 10, 260, 460, 52, 0, 10, 392, 300, 80, 0));
            for (int k = 0; k < 3; k++)
            {
                int x = 24 + k * 152, X = 24 + k * 98, g = k + 1; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Ut(n[k], UB, U(0)), x, 264, 50, 22, 18, X, 396, 80, 22, 18)); add(At(tall, Uv(d[k], UN, US, 0, k < 2 ? 85 : 0), x, 284, 62, 24, 20, X, 444, 84, 24, 20)); add(With(At(tall, Uv(l[k], UB, "#FFFFFF", tall ? 0 : 2, 98), x + 56, 264, 76, 44, 38, X, 414, 84, 34, 32), e => { e.Digits = 1; e.Smooth = 400; }));
            }
            return t;
        }

        static Theme TownMusic(bool tall)
        {
            var t = Block("miasto-muzyka", "Miasto: muzyka", tall); var i = t.Items;
            i.Add(At(tall, Town(0, "", Rn), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            // billboard: nogi, rama, okładka i lampy
            foreach (int k in new[] { 0, 1 }) i.Add(At(tall, new Element { Kind = Kind.Panel, Color = "#0B0A10" }, 46 + k * 88, 172, 6, 70, 0, 104 + k * 106, 216, 7, 160, 0)); i.Add(At(tall, new Element { Kind = Kind.Panel, Color = "#0B0A10", Radius = 4 }, 14, 18, 158, 158, 0, 58, 18, 204, 204, 0)); i.Add(At(tall, new Element { Kind = Kind.Cover, Color = U(0), Color2 = U(3), Radius = 2 }, 20, 24, 146, 146, 0, 65, 25, 190, 190, 0));
            i.Add(At(tall, new Element { Kind = Kind.Panel, Color = U(0), Radius = 3, Style = 1, Thickness = 2, Move = 2, MoveMs = 4200, MoveColor = "#FFFFFF" }, 14, 18, 158, 158, 0, 58, 18, 204, 204, 0));
            i.Add(At(tall, Uv("music.title", UB, "#FFFFFF"), 188, 12, 280, 72, 32, 16, 232, 288, 38, 30)); i.Add(At(tall, Uv("music.artist", UN, US), 188, 86, 280, 28, 23, 16, 268, 288, 28, 23));
            i.Add(At(tall, new Element { Kind = Kind.Bar, Source = "music.progress", Color = U(0), Color2 = "#50FFFFFF", Radius = 3, Smooth = 400 }, 188, 122, 280, 5, 0, 16, 304, 288, 5, 0)); i.Add(At(tall, Uv("music.time", UN, "#FFFFFF"), 188, 132, 150, 26, 21, 16, 312, 150, 26, 21)); i.Add(At(tall, Uv("time", UB, "#FFFFFF", 2), 388, 130, 80, 30, 26, 224, 310, 80, 30, 26));
            i.Add(At(tall, With(Town(2, "", 0), e => { e.Segments = tall ? 11 : 16; }), 0, 180, 480, 140, 0, 0, 340, 320, 140, 0)); return t;
        }

        static Theme TownWeather(bool tall)
        {
            var t = Block("miasto-pogoda", "Miasto: pogoda", tall); var i = t.Items; i.Add(At(tall, Town(3, "cpu.load", Rn | Tr), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(At(tall, Town(4, "cpu.load", 0), 14, 14, 240, 292, 0, 12, 12, 300, 206, 0)); i.Add(At(tall, Usky(0), 26, 26, 96, 96, 0, 24, 22, 92, 92, 0)); i.Add(With(At(tall, Uv("weather.temp", UB, "#FFFFFF", 2), 120, 24, 118, 96, 84, 150, 18, 146, 96, 88), e => e.Digits = 1));
            i.Add(At(tall, Uv("weather.city", UB, "#FFFFFF"), 32, 132, 206, 38, 32, 28, 112, 180, 34, 28)); i.Add(At(tall, Uv("weather.desc", UN, US), 32, 170, 206, 30, 24, 28, 144, 268, 28, 23)); i.Add(At(tall, Uv("weather.wind", UN, US), 32, 200, 206, 30, 24, 28, 170, 150, 28, 22)); i.Add(At(tall, Uv("time", UB, U(0), tall ? 2 : 0), 32, 232, 206, 46, 42, 200, 112, 96, 40, 34));
            for (int k = 1; k < 4; k++)
            {
                string d = k.ToString(); int y = 14 + (k - 1) * 99, Y = 230 + (k - 1) * 82, g = k; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Town(4, "cpu.load", 0), 272, y, 196, 94, 0, 12, Y, 300, 76, 0)); add(At(tall, Uv("weather.day" + d, UB, "#FFFFFF"), 284, y + 6, 66, 26, 22, 26, Y + 14, 66, 30, 24)); add(At(tall, Usky(k), 282, y + 28, 50, 44, 0, 104, Y + 5, 54, 52, 0));
                add(At(tall, Uv("weather.max" + d, UB, "#FFFFFF", 2), 338, y + 16, 60, 46, 36, 172, Y + 10, 60, 40, 34)); add(At(tall, Uv("weather.min" + d, UN, US, 2), 398, y + 22, 54, 36, 27, 236, Y + 14, 54, 34, 27));
            }
            return t;
        }

        static Theme TownMessages(bool tall)
        {
            var t = Block("miasto-wiadomosc", "Miasto: wiadomości", tall); var i = t.Items; string[] s = { "messenger", "discord", "slack" }, c = { "#C04DFF", "#6F7DFF", "#2FD6A5" };
            i.Add(At(tall, Town(5, "", 0), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0)); i.Add(With(At(tall, Uv("time", UB, "#FFFFFF"), 18, 18, 190, 62, 60, 18, 18, 190, 70, 68), e => e.Digits = 1)); i.Add(At(tall, Uv("datelong", UN, US, tall ? 0 : 2), 214, 38, 248, 30, 24, 20, 86, 280, 30, 24));
            for (int k = 0; k < 3; k++) i.Add(With(At(tall, Msg(s[k], 0, 0, 9, 9, "#FFFFFF", "#15121D", UW, 14), 8 + k * 156, 86, 152, 226, 0, 8, 124 + k * 116, 304, 114, 0), e => { e.Style = 2; e.Font = UN; e.Color3 = c[k]; })); return t;
        }

        static Theme TownNight(bool tall)
        {
            var t = new Theme { Id = "miasto-noc", Name = "Miasto: noc", Portrait = tall, Back = "#020203", Enter = 1, EnterMs = 1200 }; var i = t.Items;
            i.Add(At(tall, With(Town(0, "", Wa), e => { e.Mood = 3; e.Color = "#8A5C2E"; e.Color2 = "#1C1428"; e.Color3 = "#040307"; e.Color4 = "#08070F"; e.WarnColor = "#5A1C1C"; }), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, V(0, 0, 9, 9, "time", UB, 20, "#A07A4C", 1), 10, 2, 460, 112, 116, 4, 30, 312, 120, 122), e => { e.Digits = 1; e.DigitMs = 900; })); i.Add(At(tall, V(0, 0, 9, 9, "datelong", UN, 20, "#5E4A36", 1), 16, 280, 448, 30, 24, 4, 150, 312, 32, 25)); return t;
        }

        /// Start i koniec: światła zapalają się i gasną przez całe miasto, dzielnica po dzielnicy.
        static Theme TownGreet(bool bye, bool tall)
        {
            var t = Block(GreetId(bye, "miasto"), bye ? "Miasto: koniec" : "Miasto: start", tall); t.EnterMs = 300; t.EnterGap = 20; var i = t.Items;
            i.Add(At(tall, With(Town(0, Way(bye), Wa | Sw), e => e.Mood = bye ? 3 : 1), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0)); i.Add(At(tall, Ut("AUXEL", "Saira", "#FFFFFF", 1), 20, 6, 440, 72, 58, 4, 36, 312, 70, 54));
            i.Add(bye ? At(tall, Ut(Later, UB, "#FFFFFF", 1), 20, 268, 440, 40, 32, 4, 404, 312, 40, 32) : At(tall, Uv("hello", UB, "#FFFFFF", 1), 20, 268, 440, 40, 32, 4, 404, 312, 40, 32)); return t;
        }
    }
}
