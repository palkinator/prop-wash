// What the display shows in a game: points or number of things done on the left, the clock on the right, what to do and the last bonus above the middle, button 3 at the bottom.
namespace Wash {
  using System; using System.Collections.Generic; using Godot;

  public partial class Hud {
    Game Game { get { return st.Task as Game; } } HudPane play, chain, bonus; Game bonusOf; int bonusSeen; bool flown; double bonusAge = 9; string bonusText = ""; readonly Num[] game1 = { new Num(), new Num(), new Num(), new Num(), new Num() };
    const double BonusFull = 0.9, BonusGone = 1.5; // seconds: shown fully, then faded out until
    bool Timed(Game g) { return g.Info.Points && double.IsFinite(g.Left); } // the time that is left matters, not the time that has passed

    void SyncGame(double dt) {
      var g = Game; if (g != bonusOf) { bonusOf = g; bonusSeen = g?.Bonuses ?? 0; bonusAge = 9; bonus.Visible = flown = false; } if (g == null) return; if (g.Stage == Stage.Fly && !st.Landed) flown = true; // flown: has been in the air since the start of this game
      if (g.Bonuses != bonusSeen) { if (g.Bonuses > bonusSeen && !string.IsNullOrEmpty(g.Bonus)) { bonusAge = 0; if (bonusText != g.Bonus) { bonusText = g.Bonus; bonus.QueueRedraw(); } } bonusSeen = g.Bonuses; } else bonusAge += dt;
      bool on = bonusAge < BonusGone && g.Stage != Stage.Count; if (bonus.Visible != on) bonus.Visible = on; if (on) bonus.Modulate = new Color(1, 1, 1, bonusAge < BonusFull ? 1 : (float)((BonusGone - bonusAge)/(BonusGone - BonusFull))); // drawn once, only its strength changes
      bool c = g.Chain > 0 && g.Stage == Stage.Fly; if (chain.Visible != c) chain.Visible = c;
    }
    void PlaceGame() { chain.Place(left + (Fpv ? 0 : PanelW + 8) - 4, M + 76, 180, 44, s); bonus.Place(w/2 - 300, 130, 600, 40, s); } // with room for the dark edge of the letters
    void PaintBonus(Pen p) { p.Osd(p.Fit(bonusText, 28, 580, Style.Call), 300, 20, 28, Ui.Accent, 0); }
    void PaintChain(Pen p) { var g = Game; if (g == null) return; float a = 4 + p.Call("x", 4, 20, 20, Ui.Accent) + 3; a += p.Call(game1[0].Get(g.Chain, Math.Abs(g.Chain - Math.Round(g.Chain)) < 0.05 ? 0 : 1), a, 18, 26, Ui.Accent) + 10; const float bar = 96; p.Fill(a - 2, 14, bar + 4, 10, Ui.Edge); p.Fill(a, 16, bar, 6, Ui.Track); float k = (float)Math.Clamp(double.IsFinite(g.ChainLeft) ? g.ChainLeft : 0, 0, 1); if (k*bar*p.S >= 0.5f) p.Fill(a, 16, bar*k, 6, Ui.Accent); }

    void PaintGame(Pen p) {
      var g = Game; if (g == null || g.Stage == Stage.Count) return; bool done = g.Stage == Stage.Done; float x = left + (Fpv ? 0 : PanelW + 8), y = M + 18; var o = g.Info;
      if (o.Points) { float a = p.Call(game1[1].Get(g.Score, 0), x, y, 38, Ui.Text); p.Call(Menu.Unit(o, g.Score), x + a + 8, y + 6, 18, Ui.Text); y += 34; }
      if (g.Of > 0) { float big = o.Points ? 20 : 38, a = p.Call(game1[2].Get(Math.Min(g.Done, g.Of), 0), x, y, big, Ui.Text), low = o.Points ? 1 : 6; a += p.Call("of", x + a + 7, y + low, o.Points ? 16 : 18, Ui.Text) + 7; p.Call(game1[3].Get(g.Of, 0), x + a + 6, y + low, o.Points ? 16 : 18, Ui.Text); }
      y = M + 14; if (done) { p.Osd(g.Passed ? "FINISHED" : "GAME OVER", w/2, y + 8, 34, g.Passed ? Ui.Accent : Ui.Amber, 0); foreach (var q in p.Wrap(g.Result, 18, 640, 2, Style.Call)) { p.Osd(q, w/2, y + 42, 18, Ui.Text, 0); y += 23; } return; }
      if (!string.IsNullOrEmpty(g.Goal)) { var t = p.Wrap(g.Goal, 23, 560, 2, Style.Call); foreach (var q in t) { p.Osd(q, w/2, y, 23, Ui.Text, 0); y += 27; } } bool first = st.Landed && !flown, up = st.Landed && !st.Crashed && !st.Off && !st.Recentre && g.Time > 1.2 && (first || string.IsNullOrEmpty(g.Hint)); // one thing at a time: first how to get into the air, then the hint of the game; later it may be about standing on something
      string hint = up ? TakeOff() : first ? "" : g.Hint; if (!string.IsNullOrEmpty(hint)) foreach (var q in p.Wrap(hint, 17, 620, 2, Style.Call)) { p.Osd(q, w/2, y, 17, up ? Ui.Text : Ui.Amber, 0); y += 21; }
      if (Useful(g)) p.Osd((st.Mouse ? "Space or button 3: " : "Space: ") + o.Press, w/2, h - M - (Strip ? StripH + 16 : 12), 17, Ui.Text, 0);
    }
    // is there something to do for button 3 now? A game with targets shows the one that is next as soon as there is a parcel for it; nothing is said twice when the hint already names the button
    bool Useful(Game g) { if (string.IsNullOrEmpty(g.Info.Press) || st.Crashed || st.Landed || g.Hint != null && g.Hint.Contains("button 3")) return false; bool any = false; foreach (var t in g.Things) if (t.Kind == "target") { if (t.Next && !t.Gone) return true; any = true; } return !any; }
    string leftText = ""; int leftKey = -1;
    void PaintGameClock(Pen p) {
      var g = Game; if (g.Stage == Stage.Count) return; float y = M + 16; bool done = g.Stage == Stage.Done, limit = double.IsFinite(g.Left), late = limit && g.Left <= 10 && !done; double left = Math.Max(0, g.Left);
      if (Timed(g)) { // the last ten seconds: larger, with tenths, in amber
        float a; if (late) a = p.Osd(game1[4].Get(Math.Floor(left*10)/10, 1), right, y + 4, 46, Ui.Amber, 1); else a = p.Osd(Left(left), right, y, 34, Ui.Text, 1); p.Osd("left", right - a - 8, y + 5, 16, late ? Ui.Amber : Ui.Text, 1); y += late ? 42 : 34; }
      else { Clock2(p, 0, g.Time, y, 34, Ui.Text); y += 34; if (limit && left <= 60 && !done) { PairOf(p, "left", late ? game1[4].Get(Math.Floor(left*10)/10, 1) : Left(left), y, late ? 28 : 20, late ? Ui.Amber : Ui.Text); y += 30; } }
      if (st.Signal < 0.5) PairOf(p, "signal", num[0].Get(st.Signal*100, 0, " %"), y, 16, weak > 0 ? Ui.Amber : Ui.Text);
    }
    string Left(double t) { int k = (int)Math.Ceiling(Math.Min(t, 35999) - 1e-6); if (k != leftKey) { leftKey = k; leftText = Ui.Clock(k); } return leftText; } // rounded up: it shows 0:00 only when the time is really over
  }
}
