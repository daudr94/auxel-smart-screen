using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml.Serialization;

namespace Auxel
{
    /// Układ motywu dla ekranu o innych proporcjach, odłożony na czas używania obecnego.
    public class Form0
    {
        [XmlAttribute] public int Wide; [XmlAttribute] public bool Portrait; public List<Element> Items = new List<Element>(), Alt; public bool ShouldSerializeAlt() { return Alt != null && Alt.Count > 0; }
        public Form0 Copy() { return new Form0 { Wide = Wide, Portrait = Portrait, Items = Items.Select(e => e.Copy()).ToList(), Alt = Alt == null ? null : Alt.Select(e => e.Copy()).ToList() }; }
    }

    /// Lista motywów programu. Każdy, który do niej trafia, dostaje układ dla podłączonego ekranu.
    public class ThemeList : List<Theme>
    {
        public ThemeList(IEnumerable<Theme> l) { foreach (var t in l) Add(t); }
        public new void Add(Theme t) { Arrange.Ready(t); base.Add(t); }
    }

    public partial class App
    {
        /// Ekran się przedstawił albo użytkownik wybrał inny: motywy układają się pod jego proporcje.
        public void Reshape()
        {
            var m = Screens.Now(Cfg); if (win != null) win.ScreenText(); if (!Screens.Use(m)) return; if (win != null) win.Reshaping(); foreach (var t in Themes) Arrange.Fit(t, Screens.Wide); Log.Add("Motywy ułożone dla ekranu " + m.Id + " (" + m.L + "x" + m.S + ")"); Link.SetTheme(isAway ? Home : Current); if (win != null) win.Reshaped();
        }
        void Met(ScreenModel m) { if (quitting) return; if (Cfg.Screen == "auto" && Cfg.ScreenSeen != (m.Classic ? "" : m.Id)) { Cfg.ScreenSeen = m.Classic ? "" : m.Id; Store.Save(Cfg); } Reshape(); }
        /// id: "auto", model z listy albo "own:…".
        public void ChooseScreen(string id) { Cfg.Screen = id; Store.Save(Cfg); Link.SetScreen(Screens.Chosen(Cfg), Cfg.ScreenSend); Reshape(); }
    }

    public static partial class Arrange
    {
        static int Zero(int wide) { return wide == 480 ? 0 : wide; }
        static Theme With(Theme t, int wide, bool tall) { return new Theme { Id = t.Id, BuiltIn = t.BuiltIn, Stock = t.Stock, Wide = Zero(wide), Portrait = tall }; }

        /// Układa motyw pod inne proporcje ekranu. Każdy układ zostaje w motywie, więc powrót do poprzedniego ekranu niczego nie psuje.
        public static void Fit(Theme t, int wide)
        {
            wide = Zero(wide); if (t.Wide == wide) return; var l = t.Forms ?? new List<Form0>(); l.RemoveAll(f => f.Wide == t.Wide); l.Add(new Form0 { Wide = t.Wide, Portrait = t.Portrait, Items = t.Items, Alt = t.Alt });
            var there = l.FirstOrDefault(f => f.Wide == wide); if (there != null) { l.Remove(there); t.Portrait = there.Portrait; t.Items = there.Items; t.Alt = there.Alt; }
            else
            {   // układ 3:2 jest tym, który ktoś projektował, więc to z niego powstają pozostałe
                var from = l.FirstOrDefault(f => f.Wide == 0) ?? l.Last(); var a = With(t, from.Wide, from.Portrait); var b = With(t, wide, from.Portrait); t.Portrait = from.Portrait; t.Items = Shaped(from.Items, a.Width, a.Height, b.Width, b.Height);
                a = With(t, from.Wide, !from.Portrait); b = With(t, wide, !from.Portrait); t.Alt = from.Alt == null || from.Alt.Count == 0 ? null : Shaped(from.Alt, a.Width, a.Height, b.Width, b.Height);
            }
            t.Wide = wide; t.Forms = l;
        }
        /// Druga orientacja na innym ekranie: z drugiej orientacji układu 3:2, o ile obecny układ nie był zmieniany.
        static List<Element> TurnedFrom(Theme t, List<Element> now, bool tall)
        {
            var f = t.Forms == null ? null : t.Forms.FirstOrDefault(x => x.Wide == 0); if (f == null || f.Portrait == tall) return null; var a = With(t, 0, f.Portrait); var b = With(t, t.Wide, f.Portrait); var same = Shaped(f.Items, a.Width, a.Height, b.Width, b.Height);
            if (same.Count != now.Count || same.Where((e, i) => e.Rect != now[i].Rect).Any()) return null; a.Items = now.Select((e, i) => { var c = e.Copy(); var o = f.Items[i]; c.X = o.X; c.Y = o.Y; c.W = o.W; c.H = o.H; c.Size = o.Size; c.Thickness = o.Thickness; c.Radius = o.Radius; return c; }).ToList();
            Turn(a, tall); b = With(t, t.Wide, tall); return Shaped(a.Items, a.Width, a.Height, b.Width, b.Height);
        }

        /// Klocek, który ma własne tło albo ramkę na całość.
        static bool Card(Block b) { var r = b.Box; return b.Items.Any(e => e.Kind == Kind.Panel && e.W >= r.Width - 4 && e.H >= r.Height - 4); }
        /// Przenosi elementy na kanwę o innych proporcjach.
        public static List<Element> Shaped(List<Element> from, int w, int h, int W, int H)
        {
            var l = from.Select(e => e.Copy()).ToList(); RectangleF a = new RectangleF(0, 0, w, h), b = new RectangleF(0, 0, W, H); double k = W / (double)H / (w / (double)h); if (h > w) k = 1 / k;
            var back = l.Where(e => Decor(e, w, h)).ToList(); foreach (var e in back) Move(e, a, b); var rest = l.Where(e => !back.Contains(e)).ToList();
            bool ring = W == H && Screens.Round, near = k > .95 && k < 1.3; var bs = near ? null : Blocks(rest);
            // Osobne karty można rozłożyć na nowo. Wszystko inne tylko się rozsuwa, bo podpisy, wartości i paski muszą zostać w swoich wierszach.
            if (!near && bs.Count > 1 && bs.Count < 9 && bs.All(Card)) Justify(bs, W, H, ring ? 44 : 10, ring ? 6 : 8); else { var box = ring ? Around(rest) : a; foreach (var e in rest) Move(e, box, ring ? new RectangleF(38, 52, W - 76, H - 104) : b); } return l;
        }
        /// Układa ten układ od nowa ze zwykłego układu 3:2.
        public static bool Redo(Theme t)
        {
            if (t.Wide == 0 || t.Forms == null || !t.Forms.Any(f => f.Wide == 0)) return false; int w = t.Wide; bool tall = t.Portrait; Fit(t, 480); t.Forms.RemoveAll(f => f.Wide == w); Fit(t, w); Turn(t, tall); return true;
        }
        /// Nowy, pusty motyw od razu w proporcjach podłączonego ekranu.
        public static Theme Ready(Theme t) { Fit(t, Screens.Wide); if (t.Items.Count == 0) t.Forms = null; return t; }
    }
}
