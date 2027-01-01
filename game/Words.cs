// With an Xbox controller in the hand every text about the cap is said in the words of FPV pilots: throttle, yaw, pitch, roll. The texts themselves
// are written once, for the cap; Pen.Text and Ui.Wrap pass everything they draw through here. No Godot in this file.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq; using System.Text.RegularExpressions;

  public static class Words {
    public static bool On; static bool radio; public static bool Radio { get { return radio; } set { if (value != radio) known.Clear(); radio = value; } } /* an RC transmitter: its switches have no names, so the keys are said */ static readonly Dictionary<string, string> known = new Dictionary<string, string>();
    static readonly Dictionary<string, string> whole = new Dictionary<string, string> { // sentences that name a motion which the sticks don't have
      { "Slide the cap forward for speed, tilt it to lean, twist it to turn. Let go and the drone levels", "The right stick sets how far the drone leans, the left one climbs and turns. Let go and the drone levels" },
      { "The cap sets how far the drone tilts, its forward slide how fast it flies. Let go and it levels.", "The right stick sets how far the drone tilts. Let go and it levels." },
      { "The cap sets how far it tilts and how fast it flies. Let go: levels, slides on.", "The right stick sets how far it tilts. Let go: levels, slides on." }, { "The cap sets how far it tilts and how fast it flies. Let go: levels, brakes, stops.", "The right stick sets how far it tilts. Let go: levels, brakes, stops." },
      { "Lifting the cap changes the throttle, it stays there.", "The left stick moves the throttle, it stays there." }, { "Lifting changes it.", "The left stick changes it." }, { "Lift the cap and hold it up until", "Hold the left stick up until" },
      { "Lift the cap to rise,", "Push the left stick up to rise," }, { "Twist the cap to look around.", "Push it to the side to look around." }, { "Slide the cap forward: the further", "Push the right stick forward: the further" }, { "Lean the cap to the side and the drone slips", "Push the right stick to the side and the drone slips" }, { "first, then slide slowly", "first, then fly forward slowly" } };
    static readonly (Regex Find, string Put)[] rules = {
      R("lift off", "take off"), R("the cap tilted back", "the stick back"), R("the cap pushed down", "the throttle down"), R("lift less", "less throttle"), R("the lift(?! shaft)", "the throttle"), R("Leaning beats twisting", "Rolling beats yawing"),
      R("LET GO OF THE CAP", "LET GO OF THE STICKS"), R("the cap is back in the middle", "the sticks are back in the middle"), R("teacher's cap", "teacher's sticks"),
      R("push (?:the cap|it) down", "throttle down"), R("lifting the cap", "raising the throttle"), R("lift(?! shaft)(?: the cap| it)?", "throttle up"), R("tilt(?: the cap| it)?", "pitch"), R("lean(?: the cap| it)?", "roll"), R("slide(?: the cap| it)?", "pitch"), R("twisting", "yawing"), R("twist(?: the cap| it)?", "yaw"),
      R("the cap", "the stick") };
    static readonly (Regex Find, string Put)[] pads = {
      R("Enter, push the cap down, Esc or button 1", "A or B"), R("Arrows or slide the cap", "Stick or D-pad"), R("Enter or push the cap down", "A"), R("Esc or button 1", "B"),
      R(@"Space or button 3|button 3 or Space|button 3 \(Space\)", "A or RB"), R("R or button 4", "View"), R("button 2 or C", "Y") };
    static readonly (Regex Find, string Put)[] radios = {
      R("Enter, push the cap down, Esc or button 1", "Enter or Esc"), R("Arrows or slide the cap", "Arrows or right stick"), R("Enter or push the cap down", "Enter"), R("Esc or button 1", "Esc"),
      R(@"Space or button 3|button 3 or Space|button 3 \(Space\)", "Space"), R("R or button 4", "R"), R("button 2 or C", "C") };
    static (Regex, string) R(string find, string put) { return (new Regex(@"\b" + find + @"(?!\w)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), put); }

    public static string Say2(bool pad, string t) { return pad ? Say(t) : t; } // for the pages that are about both devices and stay as they are written
    public static string Of(string t) { return On && t != null && t.Length > 3 && char.IsLetter(t[0]) ? Say(t) : t; } // numbers and clocks never have such words
    public static string Say(string t) {
      string s; if (known.TryGetValue(t, out s)) return s; s = t; foreach (var (a, b) in whole) s = s.Replace(a, b);
      foreach (var (find, put) in (radio ? radios : pads).Concat(rules)) s = find.Replace(s, m => char.IsUpper(m.Value[0]) ? char.ToUpperInvariant(put[0]) + put.Substring(1) : put);
      if (known.Count > 3000) known.Clear(); return known[t] = s;
    }
  }
}
