using System;
using System.Collections.Generic;
using System.Linq;

namespace Auxel
{
    /// Zestaw Auxel zaprojektowany osobno dla ekranów szerokich (1280 na 320), wysokich (320 na 1280) i okrągłych (320 na 320).
    public static partial class Builtin
    {
        static string Acc { get { return Families[Own5][0][0]; } } static string Track { get { return Families[Own5][0][3]; } }
        static Theme Fresh(string id, int wide) { var t = Own(id, id, false); t.Wide = wide; return t; }
        static Element Tx(string s, string f, string c, int x, int y, int w, int h, int z, int al = 0) { return T(x, y, w, h, s, f, z, c, al); }
        static Element Vx(string s, string f, string c, int x, int y, int w, int h, int z, int al = 0, int warn = 0) { return V(x, y, w, h, s, f, z, c, al, warn, AW); }
        static Element Clock(int x, int y, int w, int h, int z, int al = 0, string c = AI) { return With(Vx("time", AL, c, x, y, w, h, z, al), e => { e.Digits = 1; e.DigitMs = 600; }); }

        static readonly string[] Six = { "auxel", "auxel-gra", "auxel-muzyka", "auxel-pogoda", "auxel-wiadomosc", "auxel-noc" };
        public static bool Shaped(string id) { return Array.IndexOf(Six, id) >= 0; }
        /// Projekt dla danego kształtu. Ekrany między 3:2 a 4:1 dostają szeroki układ ściśnięty do swojej długości.
        public static Theme Shape(string id, int wide, bool tall)
        {
            var t = wide == 320 ? RoundAuxel(id) : tall ? TallAuxel(id) : WideAuxel(id); t.Wide = wide; t.Portrait = tall; if (wide == 320 || wide == 1280) return t;
            foreach (var e in t.Items) Arrange.Move(e, tall ? new System.Drawing.RectangleF(0, 0, 320, 1280) : new System.Drawing.RectangleF(0, 0, 1280, 320), tall ? new System.Drawing.RectangleF(0, 0, 320, wide) : new System.Drawing.RectangleF(0, 0, wide, 320)); return t;
        }

        // ---------- 1:4 ----------
        static Theme TallAuxel(string id)
        {
            var t = Fresh(id, 1280); var i = t.Items; string[] n = { "CPU", "GPU", "RAM" }, l = { "cpu.load", "gpu.load", "ram.load" }, d = { "cpu.temp", "gpu.temp", "ram.used" }; Action<Trio> lanes = g =>
            {
                for (int k = 0; k < 3; k++) i.Add(Path3(g, k, l[k], 97)); for (int k = 0; k < 3; k++) { int x = g.Turn(k) + 6, y = g.Y(k); i.Add(Tag(Tx(n[k], AB, Acc, x, y - 78, 90, 32, 24), k)); i.Add(Tag(Vx(d[k], AR, AD, x, y - 44, 110, 34, 23, 0, k < 2 ? 85 : 0), k)); i.Add(Tag(With(Vx(l[k], AR, AI, 186, y - 66, 122, 58, 50, 2, 97), e => e.Digits = 1), k)); }
            };
            switch (id)
            {
                case "auxel":
                    i.Add(Clock(6, 24, 308, 116, 104, 1)); i.Add(Vx("datelong", AR, AD, 10, 146, 300, 34, 22, 1)); i.Add(With(W(20, 214, 150, 0, AI, Acc, Wet), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(Vx("weather.temp", AL, AI, 176, 230, 140, 120, 100), e => e.Digits = 3)); i.Add(Vx("weather.desc", AR, AI, 10, 372, 300, 34, 22, 1)); i.Add(Vx("music.title", AR, Acc, 10, 430, 300, 34, 20, 1)); lanes(new Trio(12, 308, 604, 1262, 172, 16, 10, 30)); break;
                case "auxel-gra":
                    n = new[] { "GPU", "CPU", "VRAM" }; l = new[] { "gpu.load", "cpu.load", "gpu.vram" }; d = new[] { "gpu.temp", "cpu.temp", "gpu.vramgb" };
                    i.Add(With(Vx("fps.now", AL, AI, 6, 20, 308, 170, 150, 1), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(Tx("FPS", AB, Acc, 20, 204, 90, 46, 36)); i.Add(Vx("fps.gen", AR, AD, 210, 208, 90, 40, 26, 2)); i.Add(Tx("1% low", AR, AD, 20, 262, 120, 40, 26)); i.Add(With(Vx("fps.low", AR, AI, 190, 256, 110, 50, 40, 2), e => e.Unit = false)); i.Add(Clock(20, 330, 280, 84, 68, 1));
                    lanes(new Trio(12, 308, 540, 1262, 160, 16, 10, 30)); i.Add(With(C(122, 910, 186, 340, "gpu.load", Acc, "#00000000"), e => { e.Source2 = "cpu.load"; e.Line2 = AI; e.Line = 3; e.Span = 60; })); break;
                case "auxel-muzyka":
                {
                    i.Add(new Element { Kind = Kind.Cover, X = 14, Y = 14, W = 292, H = 292, Radius = 10, Color = Acc, Color2 = Track, Move = 3, MoveMs = 9000, MoveSize = 35 }); i.Add(Vx("music.title", AR, AI, 14, 330, 292, 100, 38)); i.Add(Vx("music.artist", AR, Acc, 14, 440, 292, 40, 26)); i.Add(Vx("music.time", AR, AD, 14, 494, 292, 34, 22)); i.Add(Clock(10, 548, 300, 100, 84, 1));
                    var g = new Trio(12, 308, 700, 1262, 30, 16, 16, 24); i.Add(With(Path3(g, 0, "music.progress"), e => { e.Color = Acc; e.Smooth = 300; })); i.Add(With(Wire(g, 1), e => { e.Thickness = 3; e.Color = Track; })); i.Add(With(Spec(126, 770, 182, 492, 18, 0, Acc, "#00000000"), e => { e.Grad = 3; e.Color3 = Families[Own5][0][1]; e.MoveColor = AI; })); break;
                }
                case "auxel-pogoda":
                {
                    i.Add(Clock(20, 14, 280, 64, 50, 1)); i.Add(With(W(50, 86, 220, 0, AI, Acc, Wet), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(Vx("weather.temp", AL, AI, 10, 304, 300, 160, 140, 1), e => e.Digits = 3)); i.Add(Vx("weather.desc", AR, AI, 10, 470, 300, 36, 24, 1)); i.Add(Vx("weather.city", AB, Acc, 10, 510, 300, 34, 24, 1)); i.Add(Vx("weather.wind", AR, AD, 10, 548, 300, 32, 20, 1)); var g = new Gate(8, 312, 610, 1270, 14, 14, 6, 6); Arch(i, g, 60);
                    for (int k = 1; k < 4; k++) { int y = 676 + (k - 1) * 196, q = k; Action<Element> add = e => { e.Group = q; e.EnterDelay = 200 + q * 90; i.Add(e); }; add(Vx("weather.day" + k, AR, AI, 90, y, 140, 38, 28, 1)); add(W(70, y + 40, 96, k, AI, Acc, Wet)); add(Vx("weather.max" + k, AR, AI, 176, y + 38, 80, 56, 44)); add(Vx("weather.min" + k, AR, AD, 178, y + 92, 74, 38, 27)); } break;
                }
                case "auxel-wiadomosc":
                    i.Add(Clock(6, 24, 308, 116, 104, 1)); i.Add(Vx("datelong", AR, AD, 10, 146, 300, 34, 22, 1)); i.Add(Tx("Wiadomości", AR, Acc, 10, 196, 300, 40, 26, 1)); for (int k = 0; k < 3; k++) i.Add(With(Msg("#" + (k + 1), 12, 256 + k * 338, 296, 326, AI, Track, AW, 12), e => { e.Font = AR; e.Style = 1; e.EnterDelay = 200 + k * 90; })); break;
                default:
                {
                    t.Back = "#060709"; i.Add(Clock(6, 430, 308, 124, 104, 1, "#A87860")); i.Add(Vx("datelong", AR, "#6E5244", 10, 560, 300, 36, 22, 1)); var g = new Trio(-20, 320, 980, 1290, 22, 5, 50, 26); for (int k = 0; k < 3; k++) { int q = k; i.Add(With(Wire(g, k), e => { e.Move = 6; e.MoveMs = 16000; e.MoveSize = q * 4; e.Enter = 0; e.EnterDelay = 0; e.Color = "#1C1310"; e.Grad = 1; e.Color3 = q == 0 ? "#A9A29A" : "#B07C62"; })); } break;
                }
            }
            return t;
        }

        // ---------- 4:1 ----------
        static Theme WideAuxel(string id)
        {
            var t = Fresh(id, 1280); var i = t.Items; string[] n = { "CPU", "GPU", "RAM" }, l = { "cpu.load", "gpu.load", "ram.load" }, d = { "cpu.temp", "gpu.temp", "ram.used" };
            switch (id)
            {
                case "auxel":
                {
                    i.Add(Clock(24, 22, 400, 176, 158)); i.Add(Vx("datelong", AR, AD, 32, 204, 380, 34, 25)); i.Add(Vx("music.title", AR, Acc, 32, 254, 380, 30, 20));
                    var g = new Trio(424, 948, 64, 300, 84, 14, 34, 46); for (int k = 0; k < 3; k++) i.Add(Path3(g, k, l[k], 97));
                    for (int k = 0; k < 3; k++) { int x = g.Turn(k) + 14, y = g.Y(k); i.Add(Tag(Tx(n[k], AB, Acc, x, y - 42, 90, 34, 25), k)); i.Add(Tag(Vx(d[k], AR, AD, 690, y - 40, 120, 32, 22, 2, k < 2 ? 85 : 0), k)); i.Add(Tag(With(Vx(l[k], AR, AI, 816, y - 54, 132, 50, 44, 2, 97), e => e.Digits = 1), k)); }
                    i.Add(With(W(1000, 18, 124, 0, AI, Acc, Wet), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(Vx("weather.temp", AL, AI, 1136, 20, 130, 116, 96), e => e.Digits = 3)); i.Add(Vx("weather.desc", AR, AD, 1000, 146, 264, 28, 20));
                    for (int k = 1; k < 4; k++) { int x = 992 + (k - 1) * 92; i.Add(Vx("weather.day" + k, AR, AD, x, 190, 84, 24, 17, 1)); i.Add(W(x + 17, 214, 50, k, AI, Acc, Wet)); i.Add(Vx("weather.max" + k, AR, AI, x, 266, 46, 30, 22, 2)); i.Add(Vx("weather.min" + k, AR, AD, x + 48, 269, 40, 26, 16)); } break;
                }
                case "auxel-gra":
                {
                    i.Add(With(Vx("fps.now", AL, AI, 20, 8, 380, 220, 206), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(Tx("FPS", AB, Acc, 30, 240, 90, 44, 34)); i.Add(Tx("1% low", AR, AD, 128, 246, 100, 34, 23)); i.Add(With(Vx("fps.low", AR, AI, 224, 240, 80, 42, 32), e => e.Unit = false)); i.Add(Vx("fps.gen", AR, AD, 310, 246, 70, 34, 23));
                    n = new[] { "GPU", "CPU", "VRAM" }; l = new[] { "gpu.load", "cpu.load", "gpu.vram" }; d = new[] { "gpu.temp", "cpu.temp", "gpu.vramgb" }; var g = new Trio(400, 908, 64, 300, 84, 14, 34, 46); for (int k = 0; k < 3; k++) i.Add(Path3(g, k, l[k], 97));
                    for (int k = 0; k < 3; k++) { int x = g.Turn(k) + 14, y = g.Y(k); i.Add(Tag(Tx(n[k], AB, Acc, x, y - 42, 100, 34, 25), k)); i.Add(Tag(Vx(d[k], AR, AD, 650, y - 40, 120, 32, 22, 2, k < 2 ? 85 : 0), k)); i.Add(Tag(With(Vx(l[k], AR, AI, 776, y - 54, 132, 50, 44, 2, 97), e => e.Digits = 1), k)); }
                    i.Add(Clock(1080, 14, 176, 66, 56, 2)); i.Add(With(C(944, 96, 312, 190, "gpu.load", Acc, "#00000000"), e => { e.Source2 = "cpu.load"; e.Line2 = AI; e.Line = 3; e.Span = 60; })); i.Add(Tx("GPU", AB, Acc, 944, 40, 60, 28, 20)); i.Add(Tx("CPU", AB, AI, 1006, 40, 60, 28, 20)); break;
                }
                case "auxel-muzyka":
                {
                    i.Add(new Element { Kind = Kind.Cover, X = 20, Y = 20, W = 280, H = 280, Radius = 10, Color = Acc, Color2 = Track, Move = 3, MoveMs = 9000, MoveSize = 35 });
                    i.Add(Vx("music.title", AR, AI, 336, 14, 640, 74, 54)); i.Add(Vx("music.artist", AR, Acc, 338, 92, 560, 44, 32)); i.Add(Clock(1030, 10, 226, 88, 74, 2)); i.Add(Vx("music.time", AR, AD, 1090, 104, 166, 30, 22, 2));
                    var g = new Trio(330, 1256, 154, 300, 24, 14, 34, 26); i.Add(With(Path3(g, 0, "music.progress"), e => { e.Color = Acc; e.Smooth = 300; })); i.Add(With(Wire(g, 1), e => { e.Thickness = 3; e.Color = Track; }));
                    i.Add(With(Spec(426, 194, 830, 106, 64, 0, Acc, "#00000000"), e => { e.Grad = 3; e.Color3 = Families[Own5][0][1]; e.MoveColor = AI; })); break;
                }
                case "auxel-pogoda":
                {
                    i.Add(With(W(16, 40, 216, 0, AI, Acc, Wet), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(Vx("weather.temp", AL, AI, 246, 26, 260, 200, 180), e => e.Digits = 3)); i.Add(Vx("weather.desc", AR, AI, 252, 222, 300, 34, 24)); i.Add(Vx("weather.city", AB, Acc, 252, 258, 220, 32, 22)); i.Add(Clock(30, 6, 130, 46, 36)); i.Add(Vx("weather.wind", AR, AD, 430, 260, 100, 30, 20));
                    var g = new Trio(520, 1280, 92, 320, 14, 6, 34, 20); for (int k = 0; k < 3; k++) i.Add(Wire(g, k));
                    for (int k = 1; k < 4; k++) { int x = 650 + (k - 1) * 206, q = k; Action<Element> add = e => { e.Group = q; e.EnterDelay = 200 + q * 90; i.Add(e); }; add(Vx("weather.day" + k, AR, AI, x, 30, 190, 46, 32, 1)); add(W(x + 4, 160, 110, k, AI, Acc, Wet)); add(Vx("weather.max" + k, AR, AI, x + 116, 158, 90, 64, 50)); add(Vx("weather.min" + k, AR, AD, x + 118, 222, 80, 44, 32)); } break;
                }
                case "auxel-wiadomosc":
                {
                    i.Add(Clock(20, 30, 330, 150, 128)); i.Add(Vx("datelong", AR, AD, 28, 190, 320, 32, 22)); i.Add(Tx("Wiadomości", AR, Acc, 28, 240, 300, 40, 28)); var g = new Trio(330, 560, -10, 330, 0, 5, 34, 18); for (int k = 0; k < 3; k++) i.Add(With(Wire(g, k), e => { e.W = 200; }));
                    for (int k = 0; k < 3; k++) i.Add(With(Msg("#" + (k + 1), 508 + k * 254, 24, 240, 272, AI, Track, AW, 12), e => { e.Font = AR; e.Style = 1; e.EnterDelay = 200 + k * 90; })); break;
                }
                default:
                {
                    t.Back = "#060709"; i.Add(Clock(300, 4, 680, 200, 190, 1, "#A87860")); i.Add(Vx("datelong", AR, "#6E5244", 300, 204, 680, 36, 26, 1)); var g = new Trio(-30, 1280, 262, 330, 18, 5, 70, 22); for (int k = 0; k < 3; k++) { int q = k; i.Add(With(Wire(g, k), e => { e.Move = 6; e.MoveMs = 16000; e.MoveSize = q * 4; e.Enter = 0; e.EnterDelay = 0; e.Color = "#1C1310"; e.Grad = 1; e.Color3 = q == 0 ? "#A9A29A" : "#B07C62"; })); } break;
                }
            }
            return t;
        }

        // ---------- okrągły ----------
        static Element Lap(int k, string src, int warn = 0) { int m = 5 + k * 17; return With(R(m, m, 320 - 2 * m, src, Lane(k), Track, 11, warn), e => { e.WarnColor = AW; e.WarnFx = 1; e.Smooth = 900; e.Enter = 7; e.EnterDelay = k * 90; }); }
        static Element Rim(int k) { int m = 5 + k * 10; return R(m, m, 320 - 2 * m, "ram.load", Lane(k), Lane(k), 4); }
        static Theme RoundAuxel(string id)
        {
            var t = Fresh(id, 320); var i = t.Items; Action<string, string, int, int> pair = (name, src, x, y) => { i.Add(Tx(name, AB, Acc, x, y, 60, 20, 15, 1)); i.Add(With(Vx(src, AR, AI, x - 6, y + 17, 72, 32, 25, 1, 97), e => e.Digits = 1)); };
            switch (id)
            {
                case "auxel":
                    i.Add(Lap(0, "cpu.load", 97)); i.Add(Lap(1, "gpu.load", 97)); i.Add(Lap(2, "ram.load", 92)); i.Add(Clock(62, 86, 196, 66, 56, 1)); i.Add(Vx("date", AR, AD, 80, 150, 160, 24, 17, 1));
                    pair("CPU", "cpu.load", 66, 178); pair("GPU", "gpu.load", 130, 178); pair("RAM", "ram.load", 194, 178); i.Add(W(104, 244, 52, 0, AI, Acc, Wet)); i.Add(Vx("weather.temp", AL, AI, 160, 244, 70, 52, 42)); break;
                case "auxel-gra":
                    i.Add(Lap(0, "gpu.load", 97)); i.Add(Lap(1, "cpu.load", 97)); i.Add(Lap(2, "gpu.vram", 97)); i.Add(With(Vx("fps.now", AL, AI, 66, 76, 188, 88, 76, 1), e => { e.Unit = false; e.Digits = 1; e.DigitMs = 300; })); i.Add(Tx("FPS", AB, Acc, 120, 160, 80, 24, 20, 1));
                    pair("GPU", "gpu.temp", 86, 190); pair("CPU", "cpu.temp", 174, 190); i.Add(Clock(100, 258, 120, 44, 34, 1)); break;
                case "auxel-muzyka":
                    i.Add(With(Lap(0, "music.progress"), e => { e.Color = Acc; e.Smooth = 300; })); i.Add(new Element { Kind = Kind.Cover, X = 100, Y = 36, W = 120, H = 120, Radius = 60, Color = Acc, Color2 = Track }); i.Add(Vx("music.title", AR, AI, 42, 162, 236, 34, 26, 1)); i.Add(Vx("music.artist", AR, Acc, 56, 196, 208, 26, 19, 1));
                    i.Add(With(Spec(80, 228, 160, 34, 20, 0, Acc, "#00000000"), e => { e.Grad = 3; e.Color3 = Families[Own5][0][1]; e.MoveColor = AI; })); i.Add(Clock(100, 266, 120, 40, 32, 1)); break;
                case "auxel-pogoda":
                    for (int k = 0; k < 3; k++) i.Add(Rim(k)); i.Add(With(W(68, 56, 90, 0, AI, Acc, Wet), e => { e.Move = 5; e.MoveMs = 5000; })); i.Add(With(Vx("weather.temp", AL, AI, 168, 54, 96, 88, 72), e => e.Digits = 3)); i.Add(Vx("weather.desc", AR, AD, 50, 148, 220, 24, 17, 1));
                    for (int k = 1; k < 4; k++) { int x = 54 + (k - 1) * 72; i.Add(Vx("weather.day" + k, AR, AD, x, 178, 68, 22, 16, 1)); i.Add(W(x + 13, 199, 42, k, AI, Acc, Wet)); i.Add(Vx("weather.max" + k, AR, AI, x, 241, 68, 30, 23, 1)); } i.Add(Clock(115, 274, 90, 32, 25, 1, AD)); break;
                case "auxel-wiadomosc":
                    for (int k = 0; k < 3; k++) i.Add(Rim(k)); i.Add(Clock(80, 50, 160, 56, 46, 1)); for (int k = 0; k < 3; k++) i.Add(With(Msg("#" + (k + 1), 62, 112 + k * 47, 196, 43, AI, Track, AW, 8), e => e.Font = AR)); break;
                default:
                    t.Back = "#060709"; i.Add(Clock(40, 96, 240, 100, 88, 1, "#A87860")); i.Add(Vx("date", AR, "#6E5244", 70, 194, 180, 28, 19, 1)); for (int k = 0; k < 3; k++) i.Add(With(Rim(k), e => { e.Color = e.Color2 = "#2A1C16"; })); break;
            }
            return t;
        }
    }
}
