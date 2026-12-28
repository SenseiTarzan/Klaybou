using System;
using System.Linq;

namespace Klaybou
{
    public class Actor
    {
        const double DanceSeconds = 16;
        static readonly string[] Dances = { "groove", "disco", "rave", "robot", "party" };
        static readonly string[] Finales = { "happy", "flip", "confetti", "trophy", "lift" };
        static readonly Random random = new Random();
        static string finale = "";

        readonly Mascot mascot;
        string pose = "";
        bool working, music;
        int dance = random.Next(Dances.Length);
        double danced, untilSigma = SigmaDelay();

        public Actor(Mascot mascot) { this.mascot = mascot; }

        public string Pose { get { return pose; } }

        public int Rate { get { return mascot.Rate; } }

        static double SigmaDelay() { return 60 * (4 + 6 * random.NextDouble()); }

        public static string NextFinale()
        {
            var others = Finales.Where(f => f != finale).ToArray();
            finale = others[random.Next(others.Length)];
            Sprites.Ready(finale);
            return finale;
        }

        public void Forget() { pose = ""; }

        public void Mood(int workers, int waiters, bool playing)
        {
            working = workers > 0;
            music = playing && Settings.Dances && !Settings.Flat;
            Strike(working ? (music ? Dances[dance] : "work") : waiters > 0 ? "wave" : "sleep");
        }

        public void Act(Card card)
        {
            working = false;
            var next = "card " + card.Kind + card.Session.Id;
            if (next == pose) return;
            pose = next;
            if (card.Kind == CardKind.Done) mascot.Play(NextFinale());
            else if (card.Kind == CardKind.Call) mascot.Play("talk");
            else mascot.Play("raise", "wave");
        }

        void Strike(string next)
        {
            if (next == pose) return;
            if (pose == "sleep") mascot.Play("wake", next);
            else if (next == "sleep" && pose != "") mascot.Play("bedtime", next);
            else mascot.Play(next);
            pose = next;
        }

        public void Tick(double seconds)
        {
            mascot.Tick(seconds);
            if (Settings.Flat || !working || !mascot.Settled) return;
            untilSigma -= seconds;
            if (untilSigma <= 0)
            {
                untilSigma = SigmaDelay();
                if (Settings.Sigma) mascot.Play(Settings.Tarzan ? "swing" : Settings.Moldovan ? "hora" : "sigma", pose);
                return;
            }
            if (!music) return;
            danced += seconds;
            if (danced < DanceSeconds) return;
            danced = 0;
            dance = (dance + 1) % Dances.Length;
            Strike(Dances[dance]);
        }
    }
}
