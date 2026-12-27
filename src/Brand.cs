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

        /// Brama: te same trzy ścieżki po obu stronach, w lustrzanym odbiciu. Zbiegają się ku osi ekranu, na której stoi treść.
        class Gate
        {
            public int L, R, Top, Base, P, Dx, Th, Bend; public Gate(int l, int r, int top, int bas, int p, int dx, int th, int bend) { L = l; R = r; Top = top; Base = bas; P = p; Dx = dx; Th = th; Bend = bend; }
            public int Y(int i) { return Top + i * P; } public int H(int i) { return Base - Y(i); }
            /// side: 0 lewa, 1 prawa; gap: połowa wolnego miejsca na osi.
            public Element Lay(Element e, int i, int side, int gap)
            {
                int mid = (L + R) / 2, x = L + i * Dx; e.X = side == 0 ? x : mid + gap; e.W = mid - gap - x; e.Y = Y(i); e.H = H(i); e.Thickness = Th; e.Bend = Bend; e.BendTo = side == 0 ? 0 : 2; e.Group = 20 + i; e.Enter = 7; e.EnterDelay = i * 90; e.Move = 2; e.MoveMs = 6000; e.MoveSize = 30; e.MoveColor = i == 0 ? "#D0" + Families[Own5][0][0].Substring(1) : "#B0FFFFFF"; return e;
            }
        }
        static void Arch(List<Element> l, Gate g, int gap) { for (int k = 0; k < 3; k++) for (int s = 0; s < 2; s++) l.Add(g.Lay(P(0, 0, 9, 9, Lane(k)), k, s, gap)); }

        static Theme OwnMain(bool tall)
        {
            var t = Own("auxel", "Auxel", tall); var i = t.Items; string acc = Families[Own5][0][0]; var g = tall ? new Gate(10, 310, 250, 468, 62, 17, 10, 14) : new Gate(12, 468, 148, 308, 42, 22, 11, 26); int gap = tall ? 74 : 126;
            string[,] src = { { "cpu.load", "gpu.load" }, { "cpu.temp", "gpu.temp" }, { "ram.load", "gpu.vram" } }; string[] n = { "Obciążenie", "Temperatura", "Pamięć" }; int[] warn = { 97, 85, 92 };
            for (int k = 0; k < 3; k++) for (int s = 0; s < 2; s++) i.Add(g.Lay(With(B(0, 0, 9, 9, src[k, s], Lane(k), Families[Own5][0][3], warn[k]), e => { e.WarnColor = AW; e.WarnFx = 1; e.Smooth = 900; }), k, s, gap));
            for (int k = 0; k < 3; k++)
            {
                int y = g.Y(k) + g.Th / 2; i.Add(Mid(At(tall, T0(n[k], AR, AD, 1), 180, y - 12, 120, 24, 14, 100, y - 37, 120, 22, 14), k));
                for (int s = 0; s < 2; s++) i.Add(Mid(With(At(tall, V0(src[k, s], AR, AI, tall ? 1 : s == 0 ? 2 : 0, warn[k]), s == 0 ? 118 : 296, y - 18, 66, 36, 27, s == 0 ? 90 : 162, y - 15, 68, 34, 25), e => e.Digits = 1), k));
            }
            for (int s = 0; s < 2; s++) i.Add(At(tall, T0(s == 0 ? "CPU" : "GPU", AB, acc, s == 0 ? 0 : 2), s == 0 ? 54 : 346, 119, 80, 26, 18, s == 0 ? 44 : 196, 220, 80, 24, 17));
            i.Add(With(At(tall, V0("time", AL, AI, 1), 90, 0, 300, 104, 98, 6, 6, 308, 104, 96), e => { e.Digits = 1; e.DigitMs = 600; })); i.Add(At(tall, V0("datelong", AR, AD, 1), 130, 106, 220, 24, 16, 10, 112, 300, 26, 17));
            i.Add(With(At(tall, W(0, 0, 9, 0, AI, acc, Wet), 20, 20, 66, 66, 0, 92, 146, 60, 60, 0), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(At(tall, V0("weather.temp", AL, AI, 1), 390, 24, 80, 60, 44, 160, 148, 76, 56, 44));
            string[] m = { "Pobieranie", "Wysyłanie" }, f = { "net.down", "net.up" }; for (int k = 0; k < 2; k++) { int x = tall ? 60 + k * 104 : 122 + k * 122, w = tall ? 96 : 114; i.Add(At(tall, T0(m[k], AR, AD, 1), x, 262, w, 18, 13, x, 416, w, 18, 12)); i.Add(At(tall, V0(f[k], AR, AI, 1), x, 280, w, 26, 19, x, 434, w, 24, 17)); } return t;
        }
        /// Napis na osi pojawia się, gdy linie do niego dobiegną.
        static Element Mid(Element e, int i) { e.Group = 20 + i; e.EnterDelay = 260 + i * 90; return e; }
        const string Wet = "#8FB8F0"; // deszcz, śnieg i mgła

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
            var t = Own("auxel-pogoda", "Auxel: pogoda", tall); var i = t.Items; string acc = Families[Own5][0][0]; var g = tall ? new Gate(8, 312, 236, 470, 9, 10, 4, 10) : new Gate(10, 470, 146, 308, 9, 11, 4, 20); Arch(i, g, tall ? 92 : 108);
            i.Add(At(tall, V0("weather.desc", AR, AI, 1), 138, 142, 204, 30, 18, 72, 232, 176, 30, 16));
            i.Add(With(At(tall, W(0, 0, 9, 0, AI, acc, Wet), 118, 2, 112, 112, 0, 22, 44, 124, 124, 0), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(At(tall, V0("weather.temp", AL, AI), 244, 4, 150, 104, 96, 156, 52, 154, 108, 96), e => e.Digits = 3));
            i.Add(At(tall, V0("weather.city", AB, AI, 1), 130, 112, 220, 26, 19, 20, 184, 280, 30, 21)); i.Add(With(At(tall, V0("time", AL, AI), 14, 6, 100, 40, 32, 14, 8, 110, 38, 32), e => e.Digits = 1)); i.Add(At(tall, V0("weather.wind", AR, AD, 2), 396, 14, 72, 28, 17, 196, 14, 110, 28, 18));
            for (int k = 1; k < 4; k++)
            {
                string d = k.ToString(); int x = 66 + (k - 1) * 120, y = 262 + (k - 1) * 70; Action<Element> add = e => { e.Group = k; e.EnterDelay = 200 + k * 90; i.Add(e); };
                add(At(tall, V0("weather.day" + d, AR, AD, tall ? 0 : 1), x, 178, 108, 24, 17, 56, y + 16, 70, 28, 17)); add(At(tall, W(0, 0, 9, k, AI, acc, Wet), x + 25, 203, 58, 58, 0, 130, y, 60, 60, 0));
                add(At(tall, V0("weather.max" + d, AR, AI, 2), x - 6, 264, 62, 38, 29, 182, y + 11, 46, 38, 25)); add(At(tall, V0("weather.min" + d, AR, AD), x + 62, 268, 50, 32, 20, 231, y + 15, 32, 32, 16));
            }
            return t;
        }

        static Theme OwnMessages(bool tall)
        {
            var t = Own("auxel-wiadomosc", "Auxel: wiadomości", tall); var i = t.Items; string card = Families[Own5][0][3]; var g = tall ? new Gate(8, 312, 146, 470, 9, 9, 4, 8) : new Gate(10, 470, 108, 308, 9, 11, 4, 16); Arch(i, g, tall ? 78 : 88);
            i.Add(At(tall, T0("Wiadomości", AR, AI, 1), 154, 103, 172, 32, 21, 84, 141, 152, 30, 20)); string[] s = { "messenger", "discord", "slack" };
            for (int k = 0; k < 3; k++) i.Add(With(At(tall, Msg(s[k], 0, 0, 9, 9, AI, card, AW, 8), 66 + k * 120, 144, 108, 162, 0, 56, 182 + k * 97, 208, 88, 0), e => { e.Font = AR; e.Style = tall ? 0 : 1; e.EnterDelay = 200 + k * 90; }));
            i.Add(With(At(tall, V0("time", AL, AI, 1), 90, 0, 300, 82, 76, 6, 8, 308, 98, 90), e => { e.Digits = 1; e.DigitMs = 600; })); i.Add(At(tall, V0("datelong", AR, AD, 1), 130, 80, 220, 24, 16, 10, 108, 300, 26, 17)); return t;
        }

        /// Noc: spokojny zegar na środku. Trzy ścieżki przelatują pod nim jedna za drugą i znikają.
        static Theme OwnNight(bool tall)
        {
            var t = new Theme { Id = "auxel-noc", Name = "Auxel: noc", Portrait = tall, Back = "#060709", Enter = 1, EnterMs = 1200 }; var i = t.Items; var g = tall ? new Trio(-20, 320, 368, 480, 18, 5, 60, 22) : new Trio(-24, 480, 246, 320, 17, 5, 70, 21);
            for (int k = 0; k < 3; k++) i.Add(With(Wire(g, k), e => { e.Move = 6; e.MoveMs = 16000; e.MoveSize = k * 4; e.Enter = 0; e.EnterDelay = 0; e.Color = "#1C1310"; e.Grad = 1; e.Color3 = k == 0 ? "#A9A29A" : "#B07C62"; }));
            i.Add(With(At(tall, V0("time", AL, "#A87860", 1), 10, 34, 460, 146, 138, 4, 130, 312, 116, 100), e => { e.Digits = 1; e.DigitMs = 900; })); i.Add(At(tall, V0("datelong", AR, "#6E5244", 1), 16, 184, 448, 30, 20, 10, 254, 300, 28, 18)); return t;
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
