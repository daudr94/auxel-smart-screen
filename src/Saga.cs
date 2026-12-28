using System;
using System.Collections.Generic;
using System.Linq;

namespace Auxel
{
    /// Zestaw Kosmos: stary, zużyty statek z bursztynowymi lampkami. Statki, miejsca i postacie są nasze własne.
    public static partial class Builtin
    {
        const int Saga8 = 8; const string KB = "Chakra Petch Bold", KN = "Chakra Petch", KW = "#FF3B30", KS = "#CFC6B8", KT = "#FFF4E0"; static string K(int i) { return Families[Saga8][0][i]; }
        static Theme Deck(string id, string name, bool tall) { return new Theme { Id = id, Name = name, Portrait = tall, Back = K(2), Palette = 1, Family = Saga8, Enter = 1, EnterMs = 380, EnterGap = 40, EnterOrder = 1 }; }
        static Element Orbit(int style, string src, int does, int warn = 0) { return new Element { Kind = Kind.Space, Style = style, Source = src, Source2 = "gpu.temp", Does = does, Warn = warn, Align = 1, Color = K(0), Color2 = K(1), Color3 = K(2), Color4 = K(3), WarnColor = KW, Enter = 1 }; }
        static Element Kv(string src, string font, string col, int al = 0, int warn = 0) { return With(V(0, 0, 9, 9, src, font, 20, col, al, warn, KW), e => { e.Shadow = 2; e.ShadowColor = "#C0000000"; }); }
        static Element Kt(string s, string font, string col, int al = 0) { return With(T(0, 0, 9, 9, s, font, 20, col, al), e => { e.Shadow = 2; e.ShadowColor = "#C0000000"; }); }
        static Element Ksky(int day) { return new Element { Kind = Kind.WeatherIcon, Source = day.ToString(), Color = KT, Color2 = K(0), Rain = "#8FD0FF", Move = 5, MoveMs = 5000 }; }
        static Element Glass() { return new Element { Kind = Kind.Panel, Color = "#E60A0908", Radius = 7 }; }
        static Element Rim() { return new Element { Kind = Kind.Panel, Color = "#60" + K(0).Substring(1), Radius = 7, Style = 1, Thickness = 1 }; }
        const int Rw = Renderer.SpaceWeather, Hu = Renderer.SpaceHull, Tf = Renderer.SpaceTraffic;

        public static Theme Voyage(string id, bool tall)
        {
            switch (id)
            {
                case "kosmos": return SagaMain(tall); case "kosmos-gra": return SagaGame(tall); case "kosmos-muzyka": return SagaMusic(tall); case "kosmos-pogoda": return SagaWeather(tall); case "kosmos-wiadomosc": return SagaMessages(tall); case "kosmos-noc": return SagaNight(tall);
                case "start-kosmos": return SagaGreet(false, tall); case "koniec-kosmos": return SagaGreet(true, tall); default: return null;
            }
        }
        static IEnumerable<Theme> Voyages() { return new[] { "kosmos", "kosmos-gra", "kosmos-muzyka", "kosmos-pogoda", "kosmos-wiadomosc", "kosmos-noc" }.Select(x => Voyage(x, false)); }

        /// Trzy ekraniki na pulpicie: nazwa, liczba, temperatura i pasek z kresek.
        static void Screens(List<Element> i, bool tall, int y, int Y, string[] n, string[] l, string[] d)
        {
            for (int k = 0; k < 3; k++)
            {
                int x = 12 + k * 154, A2 = Y + k * 58, g = k + 1; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Glass(), x, y, 148, 86, 0, 12, A2, 296, 52, 0)); add(At(tall, Rim(), x, y, 148, 86, 0, 12, A2, 296, 52, 0)); add(At(tall, Kt(n[k], KB, K(0)), x + 10, y + 5, 66, 22, 18, 24, A2 + 4, 70, 24, 19)); add(At(tall, Kv(d[k], KN, KS, 2, k < 2 ? 85 : 0), x + 66, y + 5, 74, 22, 18, 98, A2 + 4, 80, 24, 19));
                add(With(At(tall, Kv(l[k], KB, KT, tall ? 2 : 0, 97), x + 10, y + 26, 128, 40, 38, 196, A2 + 4, 100, 44, 38), e => { e.Digits = 1; e.Smooth = 400; })); add(At(tall, new Element { Kind = Kind.Bar, Source = l[k], Color = K(0), Color2 = "#30" + K(0).Substring(1), Segments = 18, Warn = 97, WarnColor = KW, Smooth = 500 }, x + 10, y + 70, 128, 8, 0, 24, A2 + 34, 156, 8, 0));
            }
        }

        static Theme SagaMain(bool tall)
        {
            var t = Deck("kosmos", "Kosmos", tall); var i = t.Items; i.Add(At(tall, Orbit(0, "cpu.load", Rw | Hu | Tf, 83), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, Kv("time", KB, KT), 88, 16, 176, 70, 64, 60, 30, 200, 70, 60), e => { e.Digits = 1; e.DigitMs = 500; })); i.Add(At(tall, Kv("datelong", KN, KS), 90, 84, 190, 26, 18, 62, 98, 204, 26, 19)); i.Add(At(tall, Ksky(0), 88, 114, 50, 46, 0, 60, 128, 52, 48, 0)); i.Add(At(tall, Kv("weather.temp", KB, KT), 144, 116, 80, 42, 34, 118, 130, 80, 42, 34));
            Screens(i, tall, 224, 304, Name3, Load3, Sub3); return t;
        }

        static Theme SagaGame(bool tall)
        {
            var t = Deck("kosmos-gra", "Kosmos: gra", tall); var i = t.Items; string[] n = { "GPU", "CPU", "VRAM" }, l = { "gpu.load", "cpu.load", "gpu.vram" }, d = { "gpu.temp", "cpu.temp", "gpu.vramgb" };
            i.Add(At(tall, Orbit(1, "gpu.load", Hu, 83), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0)); i.Add(With(At(tall, Kv("fps.now", KB, KT, 1), 110, 56, 260, 124, 118, 30, 104, 260, 130, 122), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(At(tall, Kt("FPS", KB, K(0), 1), 200, 176, 80, 30, 26, 120, 236, 80, 32, 28));
            i.Add(At(tall, Kv("time", KB, KT, 2), 342, 18, 88, 32, 26, 196, 28, 88, 32, 26)); i.Add(At(tall, Kt("1% low", KN, KS), 52, 20, 76, 28, 20, 38, 30, 70, 28, 20)); i.Add(With(At(tall, Kv("fps.low", KB, KT), 126, 18, 60, 32, 26, 110, 28, 60, 32, 26), e => e.Unit = false));
            for (int k = 0; k < 3; k++)
            {
                int x = 14 + k * 153, X = 10 + k * 102, g = k + 1; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Glass(), x, 274, 146, 40, 0, X, 402, 96, 72, 0)); add(At(tall, Rim(), x, 274, 146, 40, 0, X, 402, 96, 72, 0)); add(At(tall, Kt(n[k], KB, K(0)), x + 8, 275, 52, 19, 15, X + 8, 404, 80, 20, 15)); add(At(tall, Kv(d[k], KN, KS, 0, k < 2 ? 85 : 0), x + 8, 293, 62, 20, 16, X + 8, 450, 84, 20, 16)); add(With(At(tall, Kv(l[k], KB, KT, tall ? 0 : 2, 98), x + 66, 276, 74, 36, 30, X + 8, 420, 84, 32, 27), e => { e.Digits = 1; e.Smooth = 400; }));
            }
            return t;
        }

        static Theme SagaMusic(bool tall)
        {
            var t = Deck("kosmos-muzyka", "Kosmos: muzyka", tall); var i = t.Items; i.Add(At(tall, With(Orbit(2, "", 0), e => e.Segments = tall ? 9 : 14), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0)); i.Add(At(tall, new Element { Kind = Kind.Panel, Color = "#B0000000", Radius = 10 }, 12, 12, 456, 122, 0, 12, 12, 296, 218, 0)); i.Add(At(tall, Rim(), 12, 12, 456, 122, 0, 12, 12, 296, 218, 0));
            i.Add(At(tall, new Element { Kind = Kind.Cover, Color = K(1), Color2 = K(3), Radius = 6 }, 20, 20, 106, 106, 0, 22, 22, 110, 110, 0)); i.Add(At(tall, Kv("music.title", KB, KT), 138, 16, 320, 36, 27, 22, 138, 276, 34, 26)); i.Add(At(tall, Kv("music.artist", KN, KS), 138, 54, 320, 26, 20, 22, 170, 276, 26, 20));
            i.Add(At(tall, new Element { Kind = Kind.Bar, Source = "music.progress", Color = K(0), Color2 = "#30" + K(0).Substring(1), Segments = 30, Smooth = 400 }, 138, 88, 320, 7, 0, 22, 202, 276, 7, 0)); i.Add(At(tall, Kv("music.time", KN, KT), 138, 100, 170, 26, 19, 142, 26, 156, 26, 19)); i.Add(At(tall, Kv("time", KB, K(0), 2), 370, 98, 88, 30, 25, 142, 56, 156, 44, 38));
            if (tall) i[i.Count - 1].Align = 0; return t;
        }

        static Theme SagaWeather(bool tall)
        {
            var t = Deck("kosmos-pogoda", "Kosmos: pogoda", tall); var i = t.Items; i.Add(At(tall, With(Orbit(3, "", Rw), e => e.Align = 0), 0, 0, 480, 320, 0, 0, 0, 320, 280, 0)); if (tall) i[0].Align = 1; t.Back = K(2);
            i.Add(At(tall, Kv("weather.temp", KB, KT, 2), 330, 4, 138, 84, 74, 186, 4, 124, 70, 60)); i.Add(At(tall, Ksky(0), 254, 12, 70, 70, 0, 8, 8, 58, 58, 0)); i.Add(At(tall, Kv("weather.city", KB, K(0), 2), 254, 86, 214, 32, 25, 12, 284, 200, 32, 25)); i.Add(At(tall, Kv("weather.desc", KN, KS, tall ? 0 : 2), 254, 118, 214, 28, 20, 12, 314, 296, 28, 20)); i.Add(At(tall, Kv("weather.wind", KN, KS, 2), 330, 146, 138, 26, 19, 190, 290, 118, 26, 19)); i.Add(At(tall, Kv("time", KB, KT), 12, 6, 90, 34, 28, 12, 66, 80, 34, 26)); if (tall) i[3].Align = 0;
            for (int k = 1; k < 4; k++)
            {
                string d = k.ToString(); int y = 178 + (k - 1) * 46, Y = 346 + (k - 1) * 44, g = k; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Glass(), 254, y, 214, 42, 0, 12, Y, 296, 40, 0)); add(At(tall, Rim(), 254, y, 214, 42, 0, 12, Y, 296, 40, 0)); add(At(tall, Kv("weather.day" + d, KB, K(0)), 264, y + 6, 54, 30, 21, 24, Y + 5, 66, 30, 21)); add(At(tall, Ksky(k), 320, y + 2, 40, 38, 0, 108, Y + 1, 44, 38, 0)); add(At(tall, Kv("weather.max" + d, KB, KT, 2), 362, y + 4, 52, 34, 27, 172, Y + 3, 60, 34, 27)); add(At(tall, Kv("weather.min" + d, KN, KS, 2), 414, y + 7, 46, 30, 21, 238, Y + 6, 56, 30, 21));
            }
            return t;
        }

        static Theme SagaMessages(bool tall)
        {
            var t = Deck("kosmos-wiadomosc", "Kosmos: wiadomości", tall); var i = t.Items; string[] s = { "messenger", "discord", "slack" }; i.Add(At(tall, With(Orbit(4, "", 0), e => { e.Color2 = K(3); }), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, Kv("time", KB, KT), 20, 34, 180, 54, 48, 20, 48, 190, 60, 54), e => e.Digits = 1)); i.Add(At(tall, Kv("datelong", KN, KS, tall ? 0 : 2), 200, 50, 260, 28, 21, 22, 106, 280, 28, 21));
            for (int k = 0; k < 3; k++) i.Add(With(At(tall, Msg(s[k], 0, 0, 9, 9, KT, K(2), KW, 8), 10 + k * 155, 94, 150, 218, 0, 10, 142 + k * 110, 300, 106, 0), e => { e.Style = 3; e.Font = KN; e.Color3 = "#5CC8FF"; })); return t;
        }

        /// Noc: statek dryfuje z wygaszonym pulpitem.
        static Theme SagaNight(bool tall)
        {
            var t = new Theme { Id = "kosmos-noc", Name = "Kosmos: noc", Portrait = tall, Back = "#000000", Enter = 1, EnterMs = 1200 }; var i = t.Items;
            i.Add(At(tall, With(Orbit(0, "", Hu | Tf), e => { e.Mood = 3; e.Color = "#7A5426"; e.Color2 = "#3A2A22"; e.Color3 = "#0B0A09"; e.Color4 = "#0E1524"; }), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0));
            i.Add(With(At(tall, V(0, 0, 9, 9, "time", KB, 20, "#9A6E36", 1), 60, 214, 360, 76, 72, 4, 312, 312, 90, 82), e => { e.Digits = 1; e.DigitMs = 900; })); i.Add(At(tall, V(0, 0, 9, 9, "datelong", KN, 20, "#5C4426", 1), 60, 286, 360, 26, 19, 4, 408, 312, 30, 21)); return t;
        }

        /// Start i koniec: silniki się rozgrzewają i statek odlatuje, a na koniec wraca na płytę.
        static Theme SagaGreet(bool bye, bool tall)
        {
            var t = Deck(GreetId(bye, "kosmos"), bye ? "Kosmos: koniec" : "Kosmos: start", tall); t.EnterMs = 250; t.EnterGap = 20; var i = t.Items; i.Add(At(tall, Orbit(5, Way(bye), 0), 0, 0, 480, 320, 0, 0, 0, 320, 480, 0)); i.Add(At(tall, Kt("AUXEL", "Saira", KT, 1), 20, 8, 440, 62, 46, 4, 30, 312, 64, 46));
            i.Add(bye ? At(tall, Kt(Later, KB, KT, 1), 20, 274, 440, 38, 27, 4, 424, 312, 40, 28) : At(tall, Kv("hello", KB, KT, 1), 20, 274, 440, 38, 27, 4, 424, 312, 40, 28)); return t;
        }
    }
}
