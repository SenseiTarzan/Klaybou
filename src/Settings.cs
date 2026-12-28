using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Media;

namespace Klaybou
{
    public enum Spot { TopLeft, Top, TopRight, Left, Right, BottomLeft, Bottom, BottomRight, Free }

    public enum Launch { Never, Windows, Claude }

    public class Choice
    {
        public readonly string Id;
        readonly string label;
        public readonly Color Color;

        public string Label { get { return Say.It(label); } }

        public Choice(string id, string label) { Id = id; this.label = label; }

        public Choice(string id, string label, byte r, byte g, byte b) : this(id, label) { Color = Color.FromRgb(r, g, b); }
    }

    public class Outfit
    {
        public readonly string Name, Hat, Face, Body, Back, Hand;

        public Outfit(string name, string hat, string face, string body, string back, string hand)
        {
            Name = name;
            Hat = hat;
            Face = face;
            Body = body;
            Back = back;
            Hand = hand;
        }

        public string[] Ids { get { return new[] { Back, Body, Face, Hat, Hand }; } }

        public bool IsWorn { get { return Ids.SequenceEqual(Settings.Worn.Select(w => w.Id)); } }
    }

    public static class Settings
    {
        public const string DefaultName = "Klaybou";
        public const int LongestName = 16;

        public static readonly Choice[] Colors =
        {
            new Choice("clay", "Argile", 0xD9, 0x77, 0x57),
            new Choice("orange", "Orange", 0xF0, 0x8A, 0x24),
            new Choice("peach", "Pêche", 0xF2, 0xB0, 0x8C),
            new Choice("red", "Rouge", 0xD6, 0x3A, 0x3A),
            new Choice("burgundy", "Bordeaux", 0x8E, 0x2A, 0x3E),
            new Choice("raspberry", "Framboise", 0xD6, 0x33, 0x6C),
            new Choice("pink", "Rose", 0xF0, 0x7F, 0xB0),
            new Choice("lavender", "Lavande", 0xB9, 0xA2, 0xEC),
            new Choice("purple", "Violet", 0x92, 0x62, 0xE0),
            new Choice("midnight", "Bleu nuit", 0x2C, 0x3E, 0x78),
            new Choice("blue", "Bleu", 0x3E, 0x7F, 0xE6),
            new Choice("sky", "Bleu ciel", 0x7C, 0xC4, 0xF2),
            new Choice("turquoise", "Turquoise", 0x2C, 0xBC, 0xBC),
            new Choice("mint", "Menthe", 0x8E, 0xDC, 0xBD),
            new Choice("green", "Vert", 0x4F, 0xB5, 0x5B),
            new Choice("forest", "Vert sapin", 0x2F, 0x6B, 0x47),
            new Choice("lime", "Citron vert", 0xA8, 0xD1, 0x3A),
            new Choice("yellow", "Jaune", 0xF0, 0xB9, 0x2E),
            new Choice("gold", "Or", 0xC9, 0x9A, 0x2E),
            new Choice("sand", "Sable", 0xD9, 0xC3, 0x9A),
            new Choice("chocolate", "Chocolat", 0x7A, 0x4B, 0x32),
            new Choice("white", "Blanc", 0xEC, 0xEA, 0xE4),
            new Choice("gray", "Gris", 0x9A, 0x9B, 0xA3),
            new Choice("charcoal", "Anthracite", 0x62, 0x64, 0x70),
            new Choice("rainbow", "Arc-en-ciel", 0xE0, 0x5A, 0x9A)
        };

        public static readonly Choice[] Hats =
        {
            new Choice("", "Aucun"), new Choice("crown", "Couronne"), new Choice("cap", "Casquette"), new Choice("tophat", "Haut-de-forme"), new Choice("santa", "Bonnet de Noël"),
            new Choice("beanie", "Bonnet à pompon"), new Choice("cowboy", "Cow-boy"), new Choice("wizard", "Sorcier"), new Choice("viking", "Viking"), new Choice("catears", "Oreilles de chat"), new Choice("halo", "Auréole"),
            new Choice("chef", "Toque"), new Choice("grad", "Chapeau de diplômé"), new Choice("bunny", "Oreilles de lapin"), new Choice("unicorn", "Licorne"), new Choice("propeller", "Casquette à hélice"), new Choice("hardhat", "Casque de chantier"),
            new Choice("flowers", "Couronne de fleurs"), new Choice("beret", "Béret"), new Choice("mohawk", "Crête"), new Choice("horns", "Cornes"), new Choice("sombrero", "Sombrero"), new Choice("gamer", "Casque gamer"), new Choice("jungle", "Cheveux de Tarzan"), new Choice("lambskin", "Cușmă")
        };

        public static readonly Choice[] Faces =
        {
            new Choice("", "Aucun"), new Choice("glasses", "Lunettes"), new Choice("moustache", "Moustache"), new Choice("eyepatch", "Pirate"), new Choice("clown", "Nez de clown"),
            new Choice("sunnies", "Lunettes de soleil"), new Choice("hearts", "Lunettes cœur"), new Choice("stereo", "Lunettes 3D"), new Choice("monocle", "Monocle"), new Choice("beard", "Barbe"), new Choice("ninja", "Masque de ninja"), new Choice("vr", "Casque VR")
        };

        public static readonly Choice[] Bodies =
        {
            new Choice("", "Aucun"), new Choice("bow", "Nœud papillon"), new Choice("scarf", "Écharpe"), new Choice("tie", "Cravate"), new Choice("chain", "Chaîne en or"), new Choice("medal", "Médaille"),
            new Choice("lei", "Collier de fleurs"), new Choice("belt", "Ceinture de champion"), new Choice("tutu", "Tutu"), new Choice("buoy", "Bouée canard"), new Choice("loincloth", "Pagne léopard"), new Choice("folkshirt", "Chemise brodée")
        };

        public static readonly Choice[] Backs =
        {
            new Choice("", "Aucun"), new Choice("cape", "Cape"), new Choice("backpack", "Sac à dos"), new Choice("jetpack", "Jetpack"), new Choice("angel", "Ailes d'ange"), new Choice("bat", "Ailes de chauve-souris"), new Choice("butterfly", "Ailes de papillon")
        };

        public static readonly Choice[] Hands =
        {
            new Choice("", "Aucun"), new Choice("sword", "Épée"), new Choice("saber", "Sabre laser"), new Choice("wand", "Baguette magique"), new Choice("pickaxe", "Pioche"), new Choice("pad", "Manette"), new Choice("balloon", "Ballon"), new Choice("cone", "Glace"), new Choice("mug", "Café"), new Choice("vine", "Liane"), new Choice("moldova", "Drapeau moldave")
        };

        public static readonly Outfit[] Outfits =
        {
            new Outfit("Gamer", "gamer", "", "chain", "", "pad"), new Outfit("Magicien", "wizard", "beard", "", "cape", "wand"), new Outfit("Guerrier viking", "viking", "beard", "belt", "", "sword"), new Outfit("Mineur", "hardhat", "", "", "backpack", "pickaxe"),
            new Outfit("Vacances", "flowers", "sunnies", "buoy", "", "cone"), new Outfit("Grand chef", "chef", "moustache", "scarf", "", "mug"), new Outfit("Diplômé", "grad", "glasses", "tie", "", "mug"), new Outfit("Champion", "crown", "sunnies", "belt", "cape", ""),
            new Outfit("Fiesta", "sombrero", "moustache", "lei", "", ""), new Outfit("Ange", "halo", "", "", "angel", "wand"), new Outfit("Diable", "horns", "", "", "bat", ""), new Outfit("Fée licorne", "unicorn", "hearts", "tutu", "butterfly", "balloon"),
            new Outfit("Ninja", "", "ninja", "", "", "sword"), new Outfit("Pilote du futur", "", "vr", "", "jetpack", "saber"), new Outfit("Rappeur", "cap", "sunnies", "chain", "", ""), new Outfit("Père Noël", "santa", "beard", "", "backpack", ""), new Outfit("Tarzan", "jungle", "", "loincloth", "", "vine"), new Outfit("Moldave", "lambskin", "", "folkshirt", "", "moldova")
        };

        public static bool Tarzan { get { return Outfits.First(o => o.Name == "Tarzan").IsWorn; } }

        public static bool Moldovan { get { return Outfits.First(o => o.Name == "Moldave").IsWorn; } }

        static readonly Random random = new Random();

        static Choice In(Choice[] rack, string id) { return rack.FirstOrDefault(c => c.Id == id) ?? rack[0]; }

        public static void Wear(Outfit outfit)
        {
            Hat = In(Hats, outfit.Hat);
            Face = In(Faces, outfit.Face);
            Body = In(Bodies, outfit.Body);
            Back = In(Backs, outfit.Back);
            Hand = In(Hands, outfit.Hand);
        }

        public static void Shuffle()
        {
            Func<Choice[], double, Choice> pick = (rack, often) => random.NextDouble() < often ? rack[random.Next(1, rack.Length)] : rack[0];
            Color = Colors[random.Next(Colors.Length)];
            Hat = pick(Hats, 0.9);
            Face = pick(Faces, 0.7);
            Body = pick(Bodies, 0.6);
            Back = pick(Backs, 0.5);
            Hand = pick(Hands, 0.6);
        }

        public static bool Rainbow { get { return Color.Id == "rainbow"; } }

        public static Choice Own(Color color)
        {
            return new Choice("#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2"), "Ta couleur", color.R, color.G, color.B);
        }

        static Choice Dye(string id)
        {
            int own;
            if (id.Length == 7 && id[0] == '#' && int.TryParse(id.Substring(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out own))
                return Own(Ui.Rgb((byte)(own >> 16), (byte)(own >> 8), (byte)own));
            return Colors.FirstOrDefault(c => c.Id == id);
        }

        public static readonly double[] Sizes = { 0.85, 1, 1.25 };

        public static event Action Changed = delegate { };

        public static string Name;
        public static Choice Color, Hat, Face, Body, Back, Hand;
        public static bool Flat, White, OnTaskbar, Dances, Sigma, Toasts, Tokens, Updates, Rings, Chimes, Guided;
        public static string Mic, Language, Money;
        public static readonly SortedDictionary<string, string> Keys = new SortedDictionary<string, string>();
        public static double Size, FreeX, FreeY;
        public static Spot Spot;
        public static Launch Launch;

        static string File { get { return Path.Combine(Setup.Data, "settings.txt"); } }

        static string Spare { get { return Path.Combine(Setup.Data, "settings.bak"); } }

        public static bool Saved { get { return System.IO.File.Exists(File) || System.IO.File.Exists(Spare); } }

        public static bool Free { get { return Spot == Spot.Free; } }

        public static Choice[] Worn { get { return new[] { Back, Body, Face, Hat, Hand }; } }

        static string LookKey { get { return Color.Id + "/" + string.Join("/", Worn.Select(w => w.Id)) + "/" + Flat; } }

        static Settings()
        {
            Reset();
            Load();
        }

        static void Reset()
        {
            Name = DefaultName;
            Color = Colors[0];
            Hat = Hats[0];
            Face = Faces[0];
            Body = Bodies[0];
            Back = Backs[0];
            Hand = Hands[0];
            Flat = White = OnTaskbar = false;
            Dances = Sigma = Toasts = Tokens = Updates = Chimes = true;
            Guided = Rings = false;
            Mic = Language = Money = "";
            Keys["close"] = Keys["list"] = Keys["talk"] = "";
            Size = 1;
            FreeX = 0.97;
            FreeY = 0.94;
            Spot = Spot.Top;
            Launch = Launch.Never;
        }

        public static void Change(Action change)
        {
            var look = LookKey;
            var spoken = Language;
            change();
            if (look != LookKey) Sprites.Clear();
            if (spoken != Language) Speak();
            Save();
            Changed();
        }

        static void Speak() { Speak(Language == "" ? Say.OfComputer : Language); }

        public static void Speak(string language) { Say.Language = language; }

        public static void Defaults()
        {
            Change(() =>
            {
                var launch = Launch;
                var guided = Guided;
                var keys = Keys.ToArray();
                Reset();
                foreach (var key in keys) Keys[key.Key] = key.Value;
                Launch = launch;
                Guided = guided;
            });
        }

        public static void Load()
        {
            var saved = Read(File) ?? Read(Spare);
            if (saved == null) return;

            Func<string, string> read = key => { string value; return saved.TryGetValue(key, out value) ? value : ""; };
            Func<string, bool, bool> flag = (key, usual) => read(key) == "" ? usual : read(key) == "yes";
            Func<string, double, double, double, double> number = (key, low, high, usual) =>
            {
                double value;
                return double.TryParse(read(key), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= low && value <= high ? value : usual;
            };

            Name = Tidy(read("name"));
            Color = Dye(read("color")) ?? Color;
            // La cape était rangée avec les accessoires du corps.
            Wear(new Outfit("", read("hat"), read("face"), read("body"), read("body") == "cape" ? "cape" : read("back"), read("hand")));
            Flat = flag("flat", Flat);
            White = flag("white", White);
            OnTaskbar = flag("taskbar", OnTaskbar);
            Dances = flag("dances", Dances);
            Sigma = flag("sigma", Sigma);
            Toasts = flag("toasts", Toasts);
            Updates = flag("updates", Updates);
            Rings = flag("rings", Rings);
            Chimes = flag("chimes", Chimes);
            Tokens = flag("tokens", Tokens);
            Guided = flag("guided", true);
            Mic = read("mic");
            foreach (var name in Keys.Keys.ToArray()) Keys[name] = read("key-" + name);
            Language = read("language");
            Money = new[] { "EUR", "USD", "none" }.Contains(read("money")) ? read("money") : "";
            Speak();
            Size = Sizes.OrderBy(s => Math.Abs(s - number("size", 0.5, 2, 1))).First();
            FreeX = number("x", 0, 1, FreeX);
            FreeY = number("y", 0, 1, FreeY);
            Spot spot;
            if (Enum.TryParse(read("spot"), out spot) && Enum.IsDefined(typeof(Spot), spot)) Spot = spot;
            Launch launch;
            if (Enum.TryParse(read("launch"), out launch) && Enum.IsDefined(typeof(Launch), launch)) Launch = launch;
        }

        // Null si le fichier manque, reste occupé ou a été coupé en cours d'écriture.
        static Dictionary<string, string> Read(string file)
        {
            for (var attempt = 1; attempt <= 10 && System.IO.File.Exists(file); attempt++)
            {
                try
                {
                    var saved = System.IO.File.ReadAllLines(file).Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.Last()[1]);
                    return saved.ContainsKey("name") || saved.ContainsKey("color") ? saved : null;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                Thread.Sleep(50);
            }
            return null;
        }

        public static void Save()
        {
            Func<bool, string> flag = b => b ? "yes" : "no";
            Func<double, string> number = d => d.ToString("0.####", CultureInfo.InvariantCulture);
            var lines = new[]
            {
                "name=" + Name, "color=" + Color.Id, "hat=" + Hat.Id, "face=" + Face.Id, "body=" + Body.Id, "back=" + Back.Id, "hand=" + Hand.Id, "flat=" + flag(Flat), "white=" + flag(White), "size=" + number(Size),
                "spot=" + Spot, "taskbar=" + flag(OnTaskbar), "x=" + number(FreeX), "y=" + number(FreeY), "launch=" + Launch,
                "dances=" + flag(Dances), "sigma=" + flag(Sigma), "toasts=" + flag(Toasts), "tokens=" + flag(Tokens), "updates=" + flag(Updates), "rings=" + flag(Rings), "chimes=" + flag(Chimes), "guided=" + flag(Guided), "mic=" + Mic, "language=" + Language, "money=" + Money
            }.Concat(Keys.Select(k => "key-" + k.Key + "=" + k.Value));
            try
            {
                Directory.CreateDirectory(Setup.Data);
                var fresh = File + ".new";
                System.IO.File.WriteAllLines(fresh, lines);
                if (Read(File) != null) System.IO.File.Replace(fresh, File, Spare);
                else
                {
                    System.IO.File.Delete(File);
                    System.IO.File.Move(fresh, File);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static string Tidy(string name)
        {
            var clean = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
            if (clean.Length > LongestName) clean = clean.Substring(0, LongestName).Trim();
            return clean == "" ? DefaultName : clean;
        }
    }
}
