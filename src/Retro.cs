using System;
using System.Collections.Generic;
using System.Linq;

namespace Auxel
{
    /// Zestaw Piksele: stara konsola w czterech odcieniach jednego koloru i stworek, który żyje tym, co dzieje się w komputerze.
    public static partial class Builtin
    {
        const int Pix6 = 6; const string XB = "Pixel Bold", XN = "Pixel"; static string X1 { get { return Families[Pix6][0][0]; } } static string X2 { get { return Families[Pix6][0][1]; } } static string X3 { get { return Families[Pix6][0][2]; } } static string X4 { get { return Families[Pix6][0][3]; } } const string XW = "#E0433A";
        static Theme Toy(string id, string name, bool tall) { return new Theme { Id = id, Name = name, Portrait = tall, Back = X4, Palette = 1, Family = Pix6, Enter = 7, EnterMs = 260, EnterGap = 35, EnterOrder = 1 }; }
        static Element Pal(string src, int style, int align, int pix, int mood = 0) { return new Element { Kind = Kind.Pet, Source = src, Source2 = "gpu.temp", Warn = 80, Style = style, Align = align, Pix = pix, Mood = mood, Color = X1, Color2 = X2, Color3 = X3, Color4 = X4, WarnColor = XW, Enter = 1 }; }
        static Element Box(string col, int rad = 8, int style = 0) { return new Element { Kind = Kind.Panel, Color = col, Radius = rad, Stair = rad > 0, Style = style, Thickness = 4 }; }
        static Element Hp(string src, int warn, int n) { return new Element { Kind = Kind.Bar, Source = src, Color = X3, Color2 = X2, Segments = n, Warn = warn, WarnColor = XW, WarnFx = 2, Smooth = 600 }; }
        static Element Sky(int day, string back) { return new Element { Kind = Kind.WeatherIcon, Source = day.ToString(), Color = X1, Color2 = X3, Color3 = back, Rain = X2, Pix = 4, Move = 5, MoveMs = 5000 }; }
        static Element Xv(string src, string font, string col, int al = 0, int warn = 0) { var e = V(0, 0, 9, 9, src, font, 20, col, al, warn, XW); return e; }
        static Element Xt(string s, string font, string col, int al = 0) { return T(0, 0, 9, 9, s, font, 20, col, al); }

        /// Panel z odczytami jak pasek życia w starej grze: nazwa, klocki, liczba i temperatura.
        static void Hud(List<Element> i, bool tall, int y, int step, int Y, int Step, string[] n, string[] l, string[] d, int[] hot)
        {
            i.Add(At(tall, Box(X1, 0), 0, y - 8, 480, 328 - y, 0, 0, Y - 8, 320, 488 - Y, 0));
            for (int k = 0; k < n.Length; k++)
            {
                int a = y + k * step, A2 = Y + k * Step, g = k + 1; Action<Element> add = e => { e.Group = g; i.Add(e); };
                add(At(tall, Xt(n[k], XB, X4), 16, a, 76, 32, 32, 16, A2, 90, 32, 32)); add(At(tall, Hp(l[k], 95, 16), 96, a + 6, 204, 20, 0, 16, A2 + 34, 288, 16, 0));
                add(With(At(tall, Xv(l[k], XB, X4, 2, 95), 306, a, 76, 32, 32, 116, A2, 84, 32, 32), e => e.Digits = 1)); add(At(tall, Xv(d[k], XB, X3, 2, hot[k]), 384, a, 84, 32, 32, 210, A2, 94, 32, 32));
            }
        }

        public static Theme Retro(string id, bool tall)
        {
            switch (id)
            {
                case "piksele": return ToyMain(tall); case "piksele-gra": return ToyGame(tall); case "piksele-muzyka": return ToyMusic(tall); case "piksele-pogoda": return ToyWeather(tall); case "piksele-wiadomosc": return ToyMessages(tall); case "piksele-noc": return ToyNight(tall);
                case "start-piksele": return ToyGreet(false, tall); case "koniec-piksele": return ToyGreet(true, tall); default: return null;
            }
        }
        static IEnumerable<Theme> Retros() { return new[] { "piksele", "piksele-gra", "piksele-muzyka", "piksele-pogoda", "piksele-wiadomosc", "piksele-noc" }.Select(x => Retro(x, false)); }

        static Theme ToyMain(bool tall)
        {
            var t = Toy("piksele", "Piksele", tall); var i = t.Items;
            i.Add(At(tall, Pal("cpu.load", 2, 2, 4), 0, 0, 480, 210, 0, 0, 0, 320, 284, 0));
            i.Add(With(At(tall, Xv("time", XB, X1), 16, 4, 250, 90, 96, 12, 4, 230, 90, 96), e => { e.Digits = 1; e.DigitMs = 500; })); i.Add(At(tall, Xv("datelong", XN, X2), 18, 92, 260, 26, 24, 14, 94, 296, 26, 24));
            i.Add(At(tall, Sky(0, X4), 312, 14, 72, 72, 0, 236, 12, 72, 72, 0)); i.Add(At(tall, Xv("weather.temp", XB, X1, tall ? 2 : 0), 392, 24, 84, 50, 48, 226, 120, 82, 34, 32));
            Hud(i, tall, 218, 34, 292, 62, Name3, Load3, Sub3, new[] { 85, 85, 0 }); return t;
        }

        static Theme ToyGame(bool tall)
        {
            var t = Toy("piksele-gra", "Piksele: gra", tall); var i = t.Items;
            i.Add(At(tall, Pal("gpu.load", 1, 2, 4), 0, 0, 480, 164, 0, 0, 0, 320, 252, 0));
            i.Add(With(At(tall, Xv("fps.now", XB, X1), 14, -2, 252, 104, 128, 12, 0, 240, 110, 128), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; }));
            i.Add(At(tall, Xt("FPS", XB, X2), 16, 102, 56, 32, 32, 246, 72, 60, 32, 32)); i.Add(At(tall, Xt("1% low", XN, X2), 84, 106, 76, 26, 24, 12, 110, 80, 26, 24)); i.Add(With(At(tall, Xv("fps.low", XB, X1), 162, 102, 60, 32, 32, 94, 106, 60, 32, 32), e => e.Unit = false)); i.Add(At(tall, Xv("time", XB, X1, 2), 384, 6, 84, 32, 32, 230, 8, 78, 32, 32));
            Hud(i, tall, 172, 50, 260, 72, new[] { "GPU", "CPU", "VRAM" }, new[] { "gpu.load", "cpu.load", "gpu.vram" }, new[] { "gpu.temp", "cpu.temp", "gpu.vramgb" }, new[] { 85, 85, 0 }); return t;
        }

        static Theme ToyMusic(bool tall)
        {
            var t = Toy("piksele-muzyka", "Piksele: muzyka", tall); var i = t.Items;
            i.Add(At(tall, Box(X1), 12, 12, 176, 176, 0, 12, 12, 176, 176, 0)); i.Add(At(tall, new Element { Kind = Kind.Cover, Pix = 4, Shades = true, Color = X1, Color2 = X2, Color3 = X3, Color4 = X4 }, 20, 20, 160, 160, 0, 20, 20, 160, 160, 0));
            i.Add(At(tall, Xv("music.title", XB, X1), 204, 8, 264, 66, 32, 12, 196, 296, 66, 32)); i.Add(At(tall, Xv("music.artist", XN, X2), 204, 78, 264, 26, 24, 12, 264, 296, 26, 24));
            i.Add(At(tall, Xv("music.time", XN, X2), 204, 106, 130, 26, 24, 12, 298, 150, 26, 24)); i.Add(With(At(tall, new Element { Kind = Kind.Bar, Source = "music.progress", Color = X1, Color2 = X3, Segments = 12, Smooth = 300 }, 204, 136, 132, 16, 0, 12, 330, 296, 16, 0), e => { }));
            i.Add(At(tall, Xv("time", XB, X1, tall ? 2 : 0), 204, 158, 132, 32, 32, 220, 294, 88, 32, 32)); i.Add(At(tall, Pal("", 0, 1, 4), 344, 104, 128, 96, 0, 188, 76, 132, 112, 0));
            i.Add(At(tall, Box(X1, 0), 0, 200, 480, 120, 0, 0, 356, 320, 124, 0)); i.Add(With(Spec(0, 0, 9, 9, tall ? 20 : 30, 3, X3, "#00" + X1.Substring(1)), e => { e.MoveColor = X4; At(tall, e, 12, 210, 456, 100, 0, 10, 366, 300, 104, 0); })); return t;
        }

        static Theme ToyWeather(bool tall)
        {
            var t = Toy("piksele-pogoda", "Piksele: pogoda", tall); var i = t.Items;
            i.Add(At(tall, Pal("cpu.load", 2, 2, 4), 0, 0, 480, 200, 0, 0, 0, 320, 264, 0));
            i.Add(At(tall, Sky(0, X4), 12, 8, 90, 90, 0, 10, 6, 90, 90, 0)); i.Add(With(At(tall, Xv("weather.temp", XB, X1), 112, 2, 180, 90, 96, 108, 2, 110, 90, 96), e => e.Digits = 1));
            i.Add(At(tall, Xv("weather.city", XB, X1), 16, 98, 250, 32, 32, 14, 98, 290, 32, 32)); i.Add(At(tall, Xv("weather.desc", XN, X1), 16, 130, 280, 26, 24, 14, 130, 290, 26, 24));
            i.Add(At(tall, Xv("time", XB, X1, 2), 376, 6, 92, 32, 32, 222, 10, 86, 32, 32)); i.Add(At(tall, Xv("weather.wind", XN, X2, 2), 348, 40, 120, 26, 24, 208, 44, 100, 26, 24));
            i.Add(At(tall, Box(X1, 0), 0, 200, 480, 120, 0, 0, 264, 320, 216, 0));
            for (int k = 1; k < 4; k++)
            {
                string d = k.ToString(); int x = 12 + (k - 1) * 154, y = 272 + (k - 1) * 68; Action<Element> add = e => { e.Group = k; i.Add(e); };
                add(At(tall, Box(X4), x, 210, 148, 100, 0, 10, y, 300, 62, 0)); add(At(tall, Sky(k, X4), x + 6, 238, 66, 66, 0, 100, y + 4, 54, 54, 0));
                add(At(tall, Xv("weather.day" + d, XN, X2, tall ? 0 : 1), x + 8, 212, 132, 26, 24, 22, y + 18, 76, 26, 24)); add(At(tall, Xv("weather.max" + d, XB, X1, 2), x + 74, 238, 64, 32, 32, 166, y + 14, 64, 32, 32)); add(At(tall, Xv("weather.min" + d, XB, X2, 2), x + 74, 270, 64, 32, 32, 234, y + 14, 64, 32, 32));
            }
            return t;
        }

        static Theme ToyMessages(bool tall)
        {
            var t = Toy("piksele-wiadomosc", "Piksele: wiadomości", tall); var i = t.Items; string[] s = { "messenger", "discord", "slack" };
            i.Add(At(tall, Pal("", 1, 1, 4, 4), 0, 0, 150, 128, 0, 0, 100, 320, 126, 0)); i.Add(At(tall, Box(X1), 152, 14, 316, 88, 0, 12, 10, 296, 84, 0)); foreach (int k in new[] { 0, 1 }) i.Add(At(tall, Box(X1, 0), 144 - k * 8, 60 + k * 8, 8 + k * 0, 16 - k * 8, 0, 172 + k * 8, 94 + k * 8, 16 - k * 8, 8, 0));
            i.Add(With(At(tall, Xv("time", XB, X4, 1), 160, 14, 300, 58, 64, 20, 10, 280, 54, 64), e => e.Digits = 1)); i.Add(At(tall, Xv("datelong", XN, X3, 1), 160, 70, 300, 26, 24, 20, 64, 280, 26, 24)); i.Add(At(tall, Box(X1, 0), 0, 128, 480, 192, 0, 0, 226, 320, 254, 0));
            for (int k = 0; k < 3; k++) i.Add(With(At(tall, Msg(s[k], 0, 0, 9, 9, X1, X4, XW, 8), 12 + k * 154, 138, 148, 172, 0, 10, 236 + k * 80, 300, 74, 0), e => { e.Font = XB; e.Style = tall ? 0 : 1; e.Stair = true; e.Pix = 4; })); return t;
        }

        /// Noc: stworek śpi pod gwiazdami, wszystko przygaszone.
        static Theme ToyNight(bool tall)
        {
            var t = new Theme { Id = "piksele-noc", Name = "Piksele: noc", Portrait = tall, Back = "#050807", Enter = 1, EnterMs = 1200 }; var i = t.Items; string a = "#4E7F66", b = "#2C4A3C", c = "#1A2E26", z = "#0B1411";
            i.Add(At(tall, With(Pal("", 1, 2, 4, 5), e => { e.Color = "#3C6350"; e.Color2 = c; e.Color3 = b; e.Color4 = z; e.Warn = 0; e.Does = 0; }), 0, 196, 480, 124, 0, 0, 330, 320, 150, 0));
            i.Add(With(At(tall, Xv("time", XB, a, 1), 10, 8, 460, 146, 160, 4, 60, 312, 118, 128), e => { e.Digits = 1; e.DigitMs = 900; })); i.Add(At(tall, Xv("datelong", XB, b, 1), 16, 156, 448, 34, 32, 4, 190, 312, 34, 32)); return t;
        }

        /// Start i koniec: stworek biegnie po ekranie razem z paskiem postępu.
        static Theme ToyGreet(bool bye, bool tall)
        {
            var t = Toy(GreetId(bye, "piksele"), bye ? "Piksele: koniec" : "Piksele: start", tall); t.EnterMs = 200; t.EnterGap = 30; var i = t.Items;
            i.Add(At(tall, bye ? Xt("PA PA!", XB, X1, 1) : Xt("AUXEL", XB, X1, 1), 40, 8, 400, 100, 112, 4, 40, 312, 100, 112)); i.Add(bye ? At(tall, Xt(Later, XB, X2, 1), 20, 112, 440, 34, 32, 4, 150, 312, 34, 32) : At(tall, Xv("hello", XB, X2, 1), 20, 112, 440, 34, 32, 4, 150, 312, 34, 32));
            i.Add(At(tall, With(Pal(Way(bye), 1, 3, 4, 2), e => { e.Warn = 0; e.Does = 0; e.MoveBack = bye; }), 0, 150, 480, 116, 0, 0, 250, 320, 160, 0)); i.Add(At(tall, Box(X1, 0), 0, 264, 480, 56, 0, 0, 408, 320, 72, 0));
            i.Add(At(tall, With(Hp(Way(bye), 0, 24), e => e.Smooth = 200), 20, 280, 440, 24, 0, 16, 432, 288, 24, 0)); return t;
        }
    }
}
