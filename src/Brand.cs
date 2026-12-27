using System;
using System.Collections.Generic;
using System.Linq;

namespace Auxel
{
    /// Zestaw Auxel: styl samego programu. Trzy równoległe ścieżki ze znaku są tu wskaźnikami, wszystkie zakręcają razem.
    public static partial class Builtin
    {
        const string AL = "Saira Light", AR = "Saira", AB = "Saira Bold", AI = "#F6F1EA", AD = "#9298AB", AW = "#FF6257"; const int Own5 = 5;
        /// Układ trzech ścieżek: początek z lewej, prawy koniec, pierwsza linia, podstawa, odstęp, grubość, pochylenie.
        class Trio
        {
            public int X0, Right, Y0, Base, P, Th, Bend; public double Dx; public Trio(int x0, int right, int y0, int bas, int p, int th, int bend, double dx = 0) { X0 = x0; Right = right; Y0 = y0; Base = bas; P = p; Th = th; Bend = bend; Dx = dx > 0 ? dx : p * Math.Sqrt(1 + bend * bend / 10000.0); }
            public int X(int i) { return (int)Math.Round(X0 + i * Dx); } public int Y(int i) { return Y0 + i * P; } public int H(int i) { return Base - Y(i); }
            public int Turn(int i) { return X(i) + H(i) * Bend / 100; } // gdzie ścieżka zakręca
            public Element Lay(Element e, int i) { e.X = X(i); e.Y = Y(i); e.W = Right - e.X; e.H = H(i); e.Thickness = Th; e.Bend = Bend; e.Group = i + 1; e.Enter = 7; e.EnterDelay = i * 90; e.Move = 2; e.MoveMs = 7000; e.MoveSize = 30; e.MoveColor = i == 0 ? "#D0" + Families[Own5][0][0].Substring(1) : "#B0FFFFFF"; return e; }
        }
        static string Lane(int i) { return i == 0 ? AI : Families[Own5][0][0]; }
        static Element Path3(Trio g, int i, string src, int warn = 0) { return g.Lay(With(B(0, 0, 9, 9, src, Lane(i), Families[Own5][0][3], warn), e => { e.WarnColor = AW; e.WarnFx = 1; e.Smooth = 900; }), i); }
        static Element Wire(Trio g, int i) { return g.Lay(P(0, 0, 9, 9, Lane(i)), i); }
        static Theme Own(string id, string name, bool tall) { var p = Families[Own5][0]; return new Theme { Id = id, Name = name, Portrait = tall, Back = p[2], Palette = 1, Family = Own5, Enter = 1, EnterMs = 700, EnterGap = 25 }; }
        /// Napis z wierszem ścieżki: ten sam klocek, pojawia się, gdy linia już dobiega.
        static Element Tag(Element e, int i) { e.Group = i + 1; e.EnterDelay = 260 + i * 90; return e; }
        /// Miejsce i wielkość pisma w poziomie albo w pionie.
        static Element At(bool tall, Element e, int x, int y, int w, int h, int size, int X, int Y, int W, int H, int Size) { e.X = tall ? X : x; e.Y = tall ? Y : y; e.W = tall ? W : w; e.H = tall ? H : h; if (e.Kind == Kind.Text || e.Kind == Kind.Value) e.Size = tall ? Size : size; return e; }
        static Element V0(string src, string font, string col, int al = 0, int warn = 0) { return V(0, 0, 9, 9, src, font, 20, col, al, warn, AW); }
        static Element T0(string s, string font, string col, int al = 0) { return T(0, 0, 9, 9, s, font, 20, col, al); }
        static Element Badge(string path) { return new Element { Kind = Kind.Picture, Path = path, Color = Families[Own5][0][0], Color2 = AI }; }

        /// Gotowy projekt motywu z zestawu Auxel w wybranej orientacji; null = to nie ten zestaw.
        public static Theme Brand(string id, bool tall)
        {
            switch (id)
            {
                case "auxel": return OwnMain(tall); case "auxel-gra": return OwnGame(tall); case "auxel-muzyka": return OwnMusic(tall); case "auxel-pogoda": return OwnWeather(tall); case "auxel-wiadomosc": return OwnMessages(tall); case "auxel-noc": return OwnNight(tall);
                case "start-auxel": return OwnGreet(false, tall); case "koniec-auxel": return OwnGreet(true, tall); case Hello: return Greet(false, tall); case Bye: return Greet(true, tall); default: return null;
            }
        }
        static IEnumerable<Theme> Brands() { return new[] { "auxel", "auxel-gra", "auxel-muzyka", "auxel-pogoda", "auxel-wiadomosc", "auxel-noc" }.Select(x => Brand(x, false)); }

        static Theme OwnMain(bool tall)
        {
            var t = Own("auxel", "Auxel", tall); var i = t.Items; string acc = Families[Own5][0][0]; var g = tall ? new Trio(12, 308, 236, 470, 60, 10, 26) : new Trio(16, 464, 148, 308, 47, 11, 50);
            for (int k = 0; k < 3; k++) i.Add(Path3(g, k, Load3[k], 90));
            for (int k = 0; k < 3; k++)
            {
                int x = g.Turn(k) + (tall ? 8 : 12), y = g.Y(k); i.Add(Tag(At(tall, T0(Name3[k], AR, AD), x, y - 30, 60, 26, 18, x, y - 42, 60, 20, 15), k)); i.Add(Tag(At(tall, V0(Sub3[k], AR, AD, tall ? 0 : 2, k < 2 ? 85 : 0), 262, y - 31, 92, 26, 18, x, y - 23, 70, 20, 14), k));
                i.Add(Tag(With(At(tall, V0(Load3[k], AR, AI, 2, 90), 360, y - 36, 104, 34, 30, 220, y - 40, 88, 36, 28), e => e.Digits = 1), k));
            }
            i.Add(With(At(tall, V0("time", AL, AI), 12, 4, 290, 98, 88, 10, 4, 300, 100, 92), e => { e.Digits = 1; e.DigitMs = 600; }));
            i.Add(With(At(tall, W(0, 0, 9, 0, AI, acc), 328, 14, 50, 50, 0, 14, 108, 48, 48, 0), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(At(tall, V0("weather.temp", AL, AI, 2), 378, 12, 86, 54, 42, 66, 108, 110, 48, 40)); if (tall) i[i.Count - 1].Align = 0;
            i.Add(At(tall, V0("datelong", AR, AD, tall ? 0 : 2), 286, 72, 178, 22, 14, 14, 162, 292, 24, 16));
            string[] n = { "Pobieranie", "Wysyłanie" }, s = { "net.down", "net.up" }; int lx = g.Turn(2) + 24; for (int k = 0; k < 2; k++) { int x = tall ? lx - 6 : lx + k * 140, y = tall ? 380 + k * 46 : 264; i.Add(At(tall, T0(n[k], AR, AD), x, y, 130, 18, 13, x, y, 130, 18, 13)); i.Add(At(tall, V0(s[k], AR, AI), x, y + 18, 130, 24, 19, x, y + 17, 130, 24, 18)); } return t;
        }

        static Theme OwnGame(bool tall)
        {
            var t = Own("auxel-gra", "Auxel: gra", tall); var i = t.Items; string acc = Families[Own5][0][0]; var g = tall ? new Trio(12, 308, 212, 470, 54, 9, 26) : new Trio(16, 464, 144, 308, 43, 10, 50); string[] n = { "GPU", "CPU", "VRAM" }, l = { "gpu.load", "cpu.load", "gpu.vram" }, d = { "gpu.temp", "cpu.temp", "gpu.vramgb" };
            for (int k = 0; k < 3; k++) i.Add(Path3(g, k, l[k], 97));
            for (int k = 0; k < 3; k++)
            {
                int x = g.Turn(k) + (tall ? 8 : 12), y = g.Y(k); i.Add(Tag(At(tall, T0(n[k], AR, AD), x, y - 28, 70, 24, 17, x, y - 40, 70, 20, 15), k)); i.Add(Tag(At(tall, V0(d[k], AR, AD, tall ? 0 : 2, k < 2 ? 85 : 0), 262, y - 29, 96, 24, 17, x, y - 22, 76, 20, 14), k)); i.Add(Tag(With(At(tall, V0(l[k], AR, AI, 2, 97), 360, y - 33, 104, 31, 27, 222, y - 38, 86, 34, 27), e => e.Digits = 1), k));
            }
            i.Add(With(At(tall, V0("fps.now", AL, AI), 12, 0, 252, 108, 100, 10, 2, 240, 112, 104), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(At(tall, T0("FPS", AB, acc, tall ? 0 : 2), 380, 14, 84, 28, 22, 14, 118, 70, 26, 20)); i.Add(At(tall, V0("fps.gen", AR, AD, 2), 284, 16, 90, 24, 17, 236, 20, 72, 24, 17));
            i.Add(At(tall, T0("1% low", AR, AD, tall ? 0 : 2), 300, 50, 110, 24, 17, 92, 120, 80, 22, 15)); i.Add(With(At(tall, V0("fps.low", AR, AI, tall ? 0 : 2), 412, 48, 52, 26, 21, 172, 118, 60, 26, 19), e => e.Unit = false)); i.Add(At(tall, V0("time", AR, AI, 2), 384, 78, 80, 24, 17, 228, 119, 80, 24, 18));
            int cx = g.Turn(2) + 26; i.Add(With(C(0, 0, 9, 9, "gpu.load", acc, "#00000000"), e => { e.Source2 = "cpu.load"; e.Line2 = AI; e.Line = 2; e.Span = 60; At(tall, e, cx, 248, 464 - cx, 58, 0, cx - 4, 342, 312 - cx, 124, 0); })); return t;
        }

        static Theme OwnMusic(bool tall)
        {
            var t = Own("auxel-muzyka", "Auxel: muzyka", tall); var i = t.Items; string acc = Families[Own5][0][0], two = Families[Own5][0][1]; var g = tall ? new Trio(12, 308, 348, 470, 16, 9, 34, 17) : new Trio(16, 464, 200, 308, 17, 9, 50, 19);
            i.Add(With(Path3(g, 0, "music.progress"), e => { e.Color = acc; e.Smooth = 300; })); foreach (int k in new[] { 1 }) i.Add(With(Wire(g, k), e => { e.Thickness = 3; e.Color = Families[Own5][0][3]; }));
            i.Add(At(tall, new Element { Kind = Kind.Cover, Radius = 6, Color = acc, Color2 = Families[Own5][0][3], Move = 3, MoveMs = 9000, MoveSize = 35 }, 16, 16, 162, 162, 0, 14, 14, 196, 196, 0));
            i.Add(At(tall, V0("music.title", AR, AI), 196, 12, 268, 72, 28, 14, 218, 292, 62, 26)); i.Add(At(tall, V0("music.artist", AR, acc), 196, 88, 268, 28, 20, 14, 282, 292, 26, 19)); i.Add(At(tall, V0("music.time", AR, AD), 196, 158, 150, 24, 17, 14, 314, 160, 24, 16)); i.Add(With(At(tall, V0("time", AL, AI, 2), 344, 146, 120, 42, 36, 216, 14, 92, 34, 28), e => e.Digits = 1));
            i.Add(With(Spec(0, 0, 9, 9, tall ? 24 : 36, 0, acc, "#00000000"), e => { e.Grad = 3; e.Color3 = two; e.MoveColor = AI; At(tall, e, 118, 230, 346, 76, 0, 96, 376, 212, 92, 0); })); return t;
        }

        static Theme OwnWeather(bool tall)
        {
            var t = Own("auxel-pogoda", "Auxel: pogoda", tall); var i = t.Items; string acc = Families[Own5][0][0]; var g = tall ? new Trio(12, 308, 236, 470, 60, 6, 26) : new Trio(16, 464, 150, 308, 48, 6, 50); for (int k = 0; k < 3; k++) i.Add(Wire(g, k));
            for (int k = 0; k < 3; k++)
            {
                int x = g.Turn(k) + (tall ? 6 : 12), y = g.Y(k); string d = (k + 1).ToString(); i.Add(Tag(At(tall, V0("weather.day" + d, AR, AD), x, y - 34, 90, 28, 19, x, y - 36, 52, 26, 15), k)); i.Add(Tag(At(tall, W(0, 0, 9, k + 1, AI, acc), 268, y - 40, 38, 38, 0, tall ? 226 : 0, y - 42, 36, 36, 0), k)); i.Add(Tag(At(tall, V0("weather.min" + d, AR, AD, 2), 316, y - 33, 62, 28, 20, 262, y - 20, 46, 18, 13), k)); i.Add(Tag(At(tall, V0("weather.max" + d, AR, AI, 2), 384, y - 38, 80, 34, 28, 262, y - 46, 46, 28, 21), k));
            }
            i.Add(With(At(tall, V0("weather.temp", AL, AI), 12, 0, 190, 100, 92, 10, 2, 190, 104, 92), e => e.Digits = 3)); i.Add(With(At(tall, W(0, 0, 9, 0, AI, acc), 198, 10, 88, 88, 0, 206, 10, 100, 100, 0), e => { e.Move = 5; e.MoveMs = 5000; }));
            i.Add(At(tall, V0("weather.city", AB, AI, tall ? 0 : 2), 300, 14, 164, 26, 20, 14, 116, 180, 26, 19)); i.Add(At(tall, V0("weather.desc", AR, AD, tall ? 0 : 2), 290, 42, 174, 24, 16, 14, 146, 292, 24, 17)); i.Add(At(tall, V0("weather.wind", AR, AD, 2), 300, 70, 164, 24, 16, 196, 118, 112, 24, 16));
            int lx = g.Turn(2) + 22; i.Add(At(tall, V0("time", AL, AI, 2), 356, 262, 108, 42, 33, lx - 4, 400, 312 - lx, 44, 34)); i.Add(At(tall, V0("date", AR, AD, tall ? 2 : 0), lx, 272, 344 - lx, 24, 16, lx - 4, 446, 312 - lx, 22, 13)); return t;
        }

        static Theme OwnMessages(bool tall)
        {
            var t = Own("auxel-wiadomosc", "Auxel: wiadomości", tall); var i = t.Items; string acc = Families[Own5][0][0], card = Families[Own5][0][3]; var g = tall ? new Trio(12, 308, 162, 470, 104, 5, 12, 22) : new Trio(16, 464, 116, 308, 66, 5, 36, 26); for (int k = 0; k < 3; k++) i.Add(Wire(g, k));
            string[] s = { "messenger", "discord", "slack" }; for (int k = 0; k < 3; k++) { int x = tall ? 12 + k * 26 : g.X(k) + (k == 0 ? 0 : 60 - k * 6), y = g.Y(k); if (tall && k > 0) x = 32 + k * 24; if (!tall && k == 0) x = 70; i.Add(Tag(At(tall, Msg(s[k], 0, 0, 9, 9, AI, card, AW, 6), x, y - 60, 464 - x, 56, 0, x, y - 96, 308 - x, 90, 0), k)); }
            i.Add(At(tall, T0("Wiadomości", AL, AI), 14, 6, 290, 42, 31, 14, 10, 200, 42, 28)); i.Add(With(At(tall, V0("time", AL, AI, 2), 330, 6, 134, 42, 34, 206, 10, 102, 42, 30), e => e.Digits = 1)); int lx = g.Turn(2) + 20; i.Add(At(tall, V0("datelong", AR, AD, 2), lx, 276, 464 - lx, 24, 16, 78, 436, 230, 24, 15)); return t;
        }

        /// Noc: te same linie, ale ciemne i nieruchome.
        static Theme OwnNight(bool tall)
        {
            var t = new Theme { Id = "auxel-noc", Name = "Auxel: noc", Portrait = tall, Back = "#060709", Enter = 1, EnterMs = 1200 }; var i = t.Items; var g = tall ? new Trio(16, 304, 372, 464, 18, 4, 40, 20) : new Trio(20, 460, 232, 304, 16, 4, 50, 18);
            for (int k = 0; k < 3; k++) i.Add(With(Wire(g, k), e => { e.Move = 0; e.Color = "#33251E"; e.EnterDelay = 0; })); i.Add(With(At(tall, V0("time", AL, "#8A6350", 1), 16, 40, 448, 140, 132, 10, 130, 300, 110, 92), e => { e.Digits = 1; e.DigitMs = 900; })); i.Add(At(tall, V0("datelong", AR, "#5A4338", 1), 16, 184, 448, 28, 20, 10, 250, 300, 26, 17)); return t;
        }

        /// Start i koniec: znak rysuje się sam i jest zarazem wskaźnikiem postępu. Przy pożegnaniu linie się cofają.
        static Theme OwnGreet(bool bye, bool tall)
        {
            var t = Own(GreetId(bye, "auxel"), bye ? "Auxel: koniec" : "Auxel: start", tall); t.EnterMs = 450; var i = t.Items; var g = tall ? new Trio(100, 220, 100, 220, 29, 12, 50) : new Trio(186, 294, 38, 146, 26, 11, 50);
            for (int k = 0; k < 3; k++) i.Add(With(Path3(g, k, Way(bye)), e => { e.Smooth = 200; e.Move = 0; e.Enter = 1; e.EnterDelay = 0; e.Group = 1; }));
            i.Add(At(tall, Badge(Word), 89, 174, 302, 46, 0, 50, 250, 220, 33, 0)); i.Add(bye ? At(tall, T0(Later, AL, AI, 1), 40, 236, 400, 38, 27, 10, 306, 300, 34, 23) : At(tall, V0("hello", AL, AI, 1), 40, 236, 400, 38, 27, 10, 306, 300, 34, 23)); i.Add(At(tall, V0(bye ? "time" : "datelong", AR, AD, 1), 40, 278, 400, 24, 15, 10, 344, 300, 24, 15)); return t;
        }
    }
}
