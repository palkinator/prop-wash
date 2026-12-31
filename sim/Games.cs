// Games: tasks with points or a clock, most of them in the city. The games themselves are in GamesHunt.cs, GamesWork.cs and GamesForge.cs.
namespace Wash {
  using System; using System.Collections.Generic; using System.Linq;

  // A thing that belongs to a game: only seen, not solid. Kind: balloon (At: middle, X up is not needed, Size: radius), parcel (Size: half its edge; carried, falling or lying), target (rings on the ground or a roof, Z up, Size: radius), fuse (sparks in the air; Fill: how far it has burnt), leader (where Guide is),
  // photo (the spot to take a picture of, X points out of the wall, Size: half height of the frame round it). Look: colour or variant. Fill 0..1: how much is done. Next: this one now. Gone: not drawn (a balloon bursts at that moment)
  public class Thing { public string Kind = "balloon"; public Pose At = Pose.Identity; public double Size = 0.4, Fill; public int Look; public bool Gone, Next; }

  public class GameInfo {
    public string Id, Name, Text, Unit = ""; public Where Where = Where.City; public int Level = 1; public Mode? Only;              // Text: up to 215 characters. Only: the way of steering if there is no choice between Acro and Angle
    public bool Points; public double Seconds, Gold, Silver, Bronze;                                                              // Points: more is better, otherwise the shortest time wins. Seconds: how long it lasts, 0 until done
    public string Press;                                                                                                          // what button 3 (Space) does in the air, for example "drop the parcel"; null: nothing
    public Func<Place, Mode, Game> Make; public int Medal(double score) { return Points ? score >= Gold ? 3 : score >= Silver ? 2 : score >= Bronze ? 1 : 0 : score <= Gold ? 3 : score <= Silver ? 2 : score <= Bronze ? 1 : 0; }
  }
  public abstract class Game : Challenge {
    public GameInfo Info; public double Score, Left = double.NaN; public int Done, Of;                                             // Score: points; in a game against the clock the seconds. Left: seconds left, NaN without a limit. Done of Of things, Of 0: not counted
    public string Bonus = ""; public int Bonuses; public double Chain, ChainLeft;                                                 // Bonus: what the last points were for ("Roll +200"); Bonuses counts up with each. Chain: factor of the combo, 0 none; ChainLeft 0..1: how long it still holds
    public double CamUp = 20;                                                                                                     // tilt of the FPV camera upwards, degrees, as the player has set it; for games about what is in the picture
    public readonly List<Thing> Things = new List<Thing>(); public readonly List<Mover> Movers = new List<Mover>();              // Movers: the game drives them itself; Main puts them into the place and takes them out again
    public Flight Guide; public double GuideAt;                                                                                   // a drone that flies ahead, seen only, and how far it is in its flight, seconds; null: none
    public virtual bool Press(Drone d, Fc f) { return false; }                                                                    // button 3 in the air; false: nothing to do with it now
    public virtual Coach Player(Place p, Drone d, Fc f, double skill, int seed) { return null; }                                  // an automatic pilot that plays the game, for the tests and the medals
  }
  public static partial class Games {
    static List<GameInfo> all; public static List<GameInfo> All { get { if (all == null) { var l = new List<GameInfo>(); Hunt(l); Work(l); Forge(l); all = l; } return all; } }
    static partial void Hunt(List<GameInfo> to); static partial void Work(List<GameInfo> to); static partial void Forge(List<GameInfo> to);
    public static GameInfo Find(string id) { return All.FirstOrDefault(g => g.Id == id); }
  }
}
