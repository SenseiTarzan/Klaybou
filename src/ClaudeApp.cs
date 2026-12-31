using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace Klaybou
{
    public class ClaudeApp : IDisposable
    {
        readonly Action<string> log;
        readonly RealPixels pixels = new RealPixels();
        readonly IntPtr window;
        readonly AutomationElement root;
        ParkedWindow parked;
        bool focusTaken, discreet;
        readonly IntPtr before;

        ClaudeApp(IntPtr window, IntPtr before, Action<string> log)
        {
            this.window = window;
            this.log = log;
            root = AutomationElement.FromHandle(window);
            this.before = before;
            parked = before == window ? null : ParkedWindow.Park(window);
            if (parked != null) log("parked at " + parked.Where);
        }

        public static ClaudeApp Connect(Action<string> log) { return Connect(log, Win.GetForegroundWindow()); }

        public static ClaudeApp Connect(Action<string> log, IntPtr before)
        {
            var window = MainWindow();
            return window == IntPtr.Zero ? null : new ClaudeApp(window, before, log);
        }

        public static bool IsOpen()
        {
            var pids = new HashSet<uint>();
            foreach (var p in Process.GetProcessesByName("claude")) using (p) pids.Add((uint)p.Id);
            return pids.Count > 0 && Win.HasAppWindow(pids);
        }

        public static bool IsInFront()
        {
            var window = MainWindow();
            return window != IntPtr.Zero && Win.GetForegroundWindow() == window;
        }

        public static IntPtr MainWindow()
        {
            foreach (var p in Process.GetProcessesByName("claude"))
                using (p)
                    if (p.MainWindowHandle != IntPtr.Zero && p.MainWindowTitle != "") return p.MainWindowHandle;
            return IntPtr.Zero;
        }

        public bool InCall { get { return Microphone.UsedByClaude() || EndButton() != null; } }

        public void ReleaseIfInFront()
        {
            if (parked == null || discreet) return;
            if (!parked.IsInFront) focusTaken = false;
            if (!parked.IsInFront || focusTaken) return;
            parked.Restore(true);
            parked = null;
            log("window released, opened by the user");
        }

        void Hide()
        {
            if (parked != null || Win.GetForegroundWindow() == window) return;
            parked = ParkedWindow.Park(window);
            log("window hidden again");
        }

        public string StartCall(Session session)
        {
            log("call to " + session.Id.Substring(0, 8));
            CloseImageViewer();
            if (!Navigate(session)) return Say.It("L'app Claude n'a pas affiché cette session.");
            AutomationElement button = null;
            Wait(8000, () => (button = Find(ControlType.Button, Labels.Start)) != null && button.Current.IsEnabled);
            if (button == null) return Say.It("L'appel vocal n'est pas disponible sur cette session.");
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                var watch = Stopwatch.StartNew();
                var opened = Click(button) && Wait(6000, Microphone.UsedByClaude);
                log("open try " + attempt + (opened ? " ok in " : " no effect in ") + watch.ElapsedMilliseconds + " ms");
                if (opened) return null;
                button = Find(ControlType.Button, Labels.Start);
                if (button == null) break;
            }
            return Say.It("L'appel n'a pas démarré. Réessaie depuis l'app Claude.");
        }

        public string SendMessage(Session session, string text)
        {
            log("message to " + session.Id.Substring(0, 8));
            discreet = true;
            CloseImageViewer();
            if (Microphone.UsedByClaude() && !Shows(session)) return Say.It("Raccroche d'abord : tu es en appel avec une autre session.");
            if (!Navigate(session)) return Say.It("L'app Claude n'a pas affiché cette session.");
            AutomationElement box = null;
            Wait(5000, () => (box = Find(ControlType.Edit, Labels.Prompt)) != null && Shows(session));
            if (box == null) return Say.It("Cette session attend un choix : réponds-lui par la voix ou ouvre-la.");
            if (Written(box) != "") return Say.It("Un brouillon est déjà écrit dans cette session. Envoie-le ou efface-le d'abord.");

            ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue(text);
            KeepFocusOut(500);
            AutomationElement send = null;
            if (!Wait(3000, () => (send = SendButton()) != null && send.Current.IsEnabled))
            {
                Erase();
                return Say.It("Le message n'est pas parti : l'app n'a pas proposé de l'envoyer.");
            }
            var watch = Stopwatch.StartNew();
            var sent = Shows(session) && Click(send) && Wait(4000, () => (box = Find(ControlType.Edit, Labels.Prompt)) == null || Written(box) == "");
            log("send" + (sent ? " ok in " : " no effect in ") + watch.ElapsedMilliseconds + " ms");
            if (sent) return null;
            Erase();
            return Say.It("Le message n'est pas parti. Réessaie.");
        }

        public string Answer(Ask ask)
        {
            log("answer to " + ask.Session.Id.Substring(0, 8) + ", " + ask.Questions.Count + " questions");
            discreet = true;
            CloseImageViewer();
            if (!Navigate(ask.Session)) return Say.It("L'app Claude n'a pas affiché cette session.");
            var stale = 0;
            for (var i = 0; i < ask.Questions.Count; i++)
            {
                // Après un premier essai coupé en route, l'app peut déjà être à une question suivante.
                var first = i;
                var shown = -1;
                if (!Wait(5000, () => (shown = ask.Questions.FindIndex(first, q => Rows(q) != null)) >= 0)) return Say.It("La question n'est plus affichée dans l'app Claude.");
                i = shown;
                try
                {
                    if (ask.Answers[i].Length == 0 ? Skip(ask.Questions[i]) : Give(ask.Questions[i], ask.Answers[i])) continue;
                    return Say.It(ask.Answers[i].Length == 0 ? "La question n'a pas été passée. Réessaie ou ouvre la session." : "Ta réponse n'est pas partie. Réessaie ou ouvre la session.");
                }
                catch (ElementNotAvailableException)
                {
                    if (++stale > 5) throw;
                    Thread.Sleep(200);
                    if (Rows(ask.Questions[i]) != null) i--;
                }
            }
            return null;
        }

        bool Give(Question question, int[] answer)
        {
            var corner = Corner(question);
            var idle = corner == null ? "" : corner.Current.Name + corner.Current.IsEnabled;
            var begun = false;
            for (var k = 0; k < question.Options.Count; k++)
            {
                var rank = k;
                var rows = Rows(question);
                if (rows == null) break;
                if (IsOn(rows[k])) begun = true;
                if (IsOn(rows[k]) == answer.Contains(k)) continue;
                if (!Click(rows[k])) return false;
                Wait(1500, () => (rows = Rows(question)) == null || IsOn(rows[rank]) == answer.Contains(rank));
            }
            if (Gone(question, 1200)) return true;
            // Tant que rien n'est choisi, le bouton du coin est grisé ou dit « Passer ».
            AutomationElement next = null;
            if (Wait(2500, () => (next = Corner(question)) != null && next.Current.IsEnabled && !Labels.Skip.Contains(next.Current.Name) && (begun || next.Current.Name + true != idle)))
            {
                log("button " + next.Current.Name);
                Click(next);
            }
            return Gone(question, 4000);
        }

        // Pendant que l'app redessine sa carte, les propositions disparaissent un instant.
        bool Gone(Question question, int milliseconds)
        {
            return Wait(milliseconds, () =>
            {
                if (Rows(question) != null) return false;
                Thread.Sleep(250);
                return Rows(question) == null;
            });
        }

        bool Skip(Question question)
        {
            AutomationElement skip = null;
            if (!Wait(1200, () => (skip = Footer(question).FirstOrDefault(b => Labels.Skip.Contains(b.Current.Name) && b.Current.IsEnabled)) != null)) return SkipInWords(question);
            if (!Click(skip))
            {
                log("skip button out of reach");
                return false;
            }
            // À la dernière question d'une série, l'app note « passée » puis attend « Tout envoyer ».
            if (!Gone(question, 1200))
            {
                AutomationElement send = null;
                if (Wait(2500, () => (send = Corner(question)) != null && send.Current.IsEnabled && !Labels.Skip.Contains(send.Current.Name))) Click(send);
            }
            var gone = Gone(question, 4000);
            log(gone ? "question skipped" : "skip had no effect");
            return gone;
        }

        // L'app n'a pas de bouton « Passer » pour une question seule à choix unique.
        bool SkipInWords(Question question)
        {
            var field = FreeField(question);
            if (field == null || Written(field) != "")
            {
                log(field == null ? "no free field" : "free field already used");
                return false;
            }
            ((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).SetValue(Say.It("Pas de préférence, choisis pour moi."));
            KeepFocusOut(400);
            AutomationElement send = null;
            var sent = Wait(3000, () => (send = SendBeside(question)) != null) && Click(send) && Gone(question, 4000);
            log(sent ? "question skipped in words" : send == null ? "no send button beside the field" : "send had no effect");
            if (!sent && (field = FreeField(question)) != null)
            {
                ((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).SetValue("");
                KeepFocusOut(400);
            }
            return sent;
        }

        AutomationElement FreeField(Question question)
        {
            var rows = Rows(question);
            if (rows == null) return null;
            var last = rows.Last().Current.BoundingRectangle;
            return root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit)).Cast<AutomationElement>()
                .FirstOrDefault(e => e.Current.BoundingRectangle.Top >= last.Bottom - 2 && e.Current.BoundingRectangle.Top < last.Bottom + 60 && e.Current.BoundingRectangle.Left >= last.Left && e.Current.BoundingRectangle.Right <= last.Right + 5);
        }

        AutomationElement SendBeside(Question question)
        {
            var field = FreeField(question);
            if (field == null) return null;
            var line = field.Current.BoundingRectangle;
            return Footer(question).FirstOrDefault(b => Labels.Send.Contains(b.Current.Name) && b.Current.IsEnabled && b.Current.BoundingRectangle.Left >= line.Right - 10 && b.Current.BoundingRectangle.Top < line.Bottom + 40);
        }

        public string Decide(Permit permit, bool allow)
        {
            log((allow ? "allow" : "deny") + " asked for " + permit.Session.Id.Substring(0, 8));
            discreet = true;
            CloseImageViewer();
            if (!Navigate(permit.Session)) return Say.It("L'app Claude n'a pas affiché cette session.");
            AutomationElement button = null;
            if (!Wait(5000, () => (button = Choice(permit.Request, allow)) != null))
            {
                log("no matching permission card");
                return Say.It("L'app Claude ne montre pas cette demande. Ouvre la session pour répondre.");
            }
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                // La carte a pu changer depuis que la demande a été lue.
                if (!permit.Request.StillAsked())
                {
                    log("request no longer pending, try " + attempt);
                    return attempt > 1 ? null : Say.It("L'app Claude ne montre pas cette demande. Ouvre la session pour répondre.");
                }
                var pressed = string.Join(".", button.GetRuntimeId());
                Click(button);
                if (Wait(1800, () => Choice(permit.Request, allow) == null))
                {
                    log("permission answered, try " + attempt);
                    return null;
                }
                button = Choice(permit.Request, allow);
                // Un autre bouton veut dire une autre demande, que personne n'a encore lue.
                if (button == null || string.Join(".", button.GetRuntimeId()) != pressed) return null;
            }
            return Say.It("Ta réponse n'est pas partie. Réessaie ou ouvre la session.");
        }

        AutomationElement Choice(Request request, bool allow)
        {
            foreach (var deny in PageButtons().Where(b => Named(b, Labels.Deny)))
            {
                var card = deny;
                for (var up = 0; up < 20 && card != null && !card.Current.ClassName.Contains("epitaxy-approval-card"); up++) card = TreeWalker.RawViewWalker.GetParent(card);
                if (card == null || !card.Current.ClassName.Contains("epitaxy-approval-card")) continue;
                var parts = card.FindAll(TreeScope.Descendants, Condition.TrueCondition).Cast<AutomationElement>().ToList();
                if (!Proves(card, request) || !request.Whole && request.Rivals.Any(o => o.Whole && o.Proofs.Count > 0 && Proves(card, o))) continue;
                if (!allow) return deny;
                var buttons = parts.Where(p => p.Current.ControlType == ControlType.Button && p.Current.IsEnabled).ToList();
                var once = buttons.Where(b => Named(b, Labels.AllowOnce)).Concat(buttons.Where(b => Labels.Allow.Contains(b.Current.Name))).FirstOrDefault();
                if (once != null) return once;
            }
            return null;
        }

        static bool Proves(AutomationElement card, Request request)
        {
            return request.Proofs.All(p => request.Whole ? Shows(card, p) : Request.Names(Words(card), p));
        }

        // Le raccourci clavier peut suivre le nom : « Refuser Échap ».
        static bool Named(AutomationElement button, string[] names)
        {
            var name = button.Current.Name;
            return names.Any(n => name == n || name.StartsWith(n + " ", StringComparison.Ordinal));
        }

        // La commande est dans un élément « code », un texte qui en contient d'autres, visible seulement dans l'arbre brut.
        // Le reste de la carte ne prouve rien : la description pourrait citer une autre commande.
        static bool Shows(AutomationElement card, string proof)
        {
            using (new CacheRequest { TreeFilter = Automation.RawViewCondition }.Activate())
            {
                var texts = card.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>().ToList();
                var codes = texts.Where(t => t.FindFirst(TreeScope.Children, Condition.TrueCondition) != null).ToList();
                return codes.Count > 0 ? codes.All(c => Request.Same(string.Concat(Words(c)), proof)) : proof.StartsWith("http") && texts.Any(t => Request.Same(t.Current.Name, proof));
            }
        }

        static List<string> Words(AutomationElement node)
        {
            return node.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)).Cast<AutomationElement>().Select(p => p.Current.Name).ToList();
        }

        static bool IsOn(AutomationElement row)
        {
            object pattern;
            return row.TryGetCurrentPattern(TogglePattern.Pattern, out pattern) && ((TogglePattern)pattern).Current.ToggleState == ToggleState.On;
        }

        static string Plain(string text) { return Regex.Replace(text, @"[\s*_`]+", ""); }

        List<AutomationElement> Rows(Question question)
        {
            var toggles = root.FindAll(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty, true),
                new OrCondition(new[] { ControlType.Button, ControlType.CheckBox, ControlType.RadioButton }.Select(t => (Condition)new PropertyCondition(AutomationElement.ControlTypeProperty, t)).ToArray()))).Cast<AutomationElement>().Select(b => new { Button = b, Name = Plain(b.Current.Name) }).ToList();
            var rows = question.Options.Select(o => toggles.LastOrDefault(t => t.Name == Plain(o.Key + o.Value) || o.Value == "" && t.Name == Plain(o.Key))).ToList();
            return rows.Any(r => r == null) ? null : rows.Select(r => r.Button).ToList();
        }

        AutomationElement Corner(Question question)
        {
            return Footer(question).OrderBy(b => b.Current.BoundingRectangle.Bottom + b.Current.BoundingRectangle.Right).LastOrDefault();
        }

        List<AutomationElement> Footer(Question question)
        {
            var rows = Rows(question);
            if (rows == null) return new List<AutomationElement>();
            var last = rows.Last().Current.BoundingRectangle;
            return PageButtons().Where(b => b.Current.BoundingRectangle.Top > last.Bottom && b.Current.BoundingRectangle.Top < last.Bottom + 140 && b.Current.BoundingRectangle.Left > last.Left - 5 && b.Current.BoundingRectangle.Right < last.Right + 20).ToList();
        }

        void Erase()
        {
            var box = Find(ControlType.Edit, Labels.Prompt);
            if (box != null) ((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).SetValue("");
            KeepFocusOut(500);
        }

        // SetValue donne le focus à Claude avec un léger retard : on surveille un court instant pour le rendre.
        void KeepFocusOut(int milliseconds)
        {
            Until(milliseconds, () => { GiveFocusBack(before); return false; });
        }

        static string Written(AutomationElement box)
        {
            return (((ValuePattern)box.GetCurrentPattern(ValuePattern.Pattern)).Current.Value ?? "").Trim('\n', '\r', ' ', '\uFEFF', '\u200B');
        }

        AutomationElement SendButton()
        {
            var box = Find(ControlType.Edit, Labels.Prompt);
            if (box == null) return null;
            var line = box.Current.BoundingRectangle;
            return PageButtons().FirstOrDefault(b => Labels.Send.Contains(b.Current.Name)
                && b.Current.BoundingRectangle.Top > line.Top - 20 && b.Current.BoundingRectangle.Top < line.Bottom + 60);
        }

        public bool EndCall()
        {
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                Hide();
                AutomationElement button = null;
                Wait(2500, () => (button = EndButton()) != null || !Microphone.UsedByClaude());
                if (button == null) return !Microphone.UsedByClaude();
                var watch = Stopwatch.StartNew();
                var ended = Click(button) && Wait(2000, () => !Microphone.UsedByClaude());
                log("hang up try " + attempt + (ended ? " ok in " : " no effect in ") + watch.ElapsedMilliseconds + " ms");
                if (ended)
                {
                    Wait(2500, () => EndButton() == null);
                    return true;
                }
            }
            return false;
        }

        public void Dispose()
        {
            if (parked != null)
            {
                log("unparked from " + parked.Where);
                parked.Restore(!focusTaken && !discreet);
            }
            parked = null;
            pixels.Dispose();
        }

        bool Navigate(Session session)
        {
            if (Shows(session)) return true;
            var links = new List<AutomationElement>();
            Wait(2500, () => (links = Links(session)).Count > 0);
            foreach (var link in links)
            {
                var watch = Stopwatch.StartNew();
                if (!Click(link) || !Wait(3000, () => Shows(session))) continue;
                log("session shown in " + watch.ElapsedMilliseconds + " ms");
                return true;
            }
            log(links.Count == 0 ? "session not in sidebar" : "sidebar click had no effect");
            return OpenByLink(session);
        }

        // Ce lien donne toujours le focus à Claude : la fenêtre est hors écran, il reste à le rendre au jeu.
        bool OpenByLink(Session session)
        {
            var watch = Stopwatch.StartNew();
            var front = Win.GetForegroundWindow();
            focusTaken = parked != null;
            Process.Start(session.Link);
            var shown = Until(6000, () => { GiveFocusBack(front); return Shows(session); });
            Until(600, () => { GiveFocusBack(front); return false; });
            focusTaken = parked != null && parked.IsInFront;
            log("direct link" + (shown ? " ok in " : " no effect in ") + watch.ElapsedMilliseconds + " ms" + (focusTaken ? ", focus not returned" : ""));
            return shown;
        }

        void GiveFocusBack(IntPtr front)
        {
            if (front != window && Win.GetForegroundWindow() == window) Win.Activate(front);
        }

        bool Wait(int milliseconds, Func<bool> ready)
        {
            return Until(milliseconds, () => { ReleaseIfInFront(); return ready(); });
        }

        void CloseImageViewer()
        {
            try
            {
                Wait(2500, () => PageButtons().Count > 0);
                if (!ViewerOpen()) return;
                var close = PageButtons().FirstOrDefault(b => Labels.Close.Contains(b.Current.Name));
                if (close != null && Click(close)) log("image viewer closed: " + Wait(2000, () => !ViewerOpen()));
            }
            catch (ElementNotAvailableException) { }
        }

        bool ViewerOpen()
        {
            var names = PageButtons().Select(b => b.Current.Name).ToList();
            return names.Any(n => Labels.Zoom.Any(z => n.StartsWith(z, StringComparison.Ordinal))) && !names.Any(n => Labels.Menu.Contains(n));
        }

        List<AutomationElement> PageButtons()
        {
            return root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button))
                .Cast<AutomationElement>()
                .Where(b => b.Current.ClassName != "WinCaptionButton")
                .ToList();
        }

        List<AutomationElement> Links(Session session)
        {
            var id = session.Link.Substring(session.Link.IndexOf("local_", StringComparison.Ordinal));
            return root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink))
                .Cast<AutomationElement>()
                .Where(l => l.Current.Name == session.Name || l.Current.Name.StartsWith(session.Name + " ", StringComparison.Ordinal))
                .OrderBy(l => Address(l).Contains(id) ? 0 : 1)
                .ThenBy(l => l.Current.Name.Length)
                .Take(3)
                .ToList();
        }

        static string Address(AutomationElement link)
        {
            object pattern;
            return link.TryGetCurrentPattern(ValuePattern.Pattern, out pattern) ? ((ValuePattern)pattern).Current.Value ?? "" : "";
        }

        // Deux sessions peuvent porter le même nom : l'adresse de la page dit laquelle est affichée.
        bool Shows(Session session)
        {
            if (!Regex.IsMatch(root.Current.Name, "^" + Regex.Escape(session.Name) + " [—–-] ")) return false;
            var told = new List<string>();
            // L'app décrit sa page un instant après avoir changé son titre.
            Until(1500, () => (told = Told()).Count > 0);
            return told.Count == 0 || told.Any(id => session.Link != null && session.Link.EndsWith("=" + id, StringComparison.Ordinal));
        }

        List<string> Told()
        {
            return root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document)).Cast<AutomationElement>()
                .Select(page => Regex.Match(Address(page), "/((local|session|cse)_[A-Za-z0-9-]+)").Groups[1].Value)
                .Where(id => id != "")
                .ToList();
        }

        AutomationElement EndButton()
        {
            return Find(ControlType.Button, Labels.End);
        }

        AutomationElement Find(ControlType type, string[] names)
        {
            try
            {
                return root.FindFirst(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, type),
                    new OrCondition(names.Select(n => (Condition)new PropertyCondition(AutomationElement.NameProperty, n)).ToArray())));
            }
            catch (ElementNotAvailableException) { return null; }
        }

        // InvokePattern ferait passer la fenêtre Claude devant le jeu ; un clic posté ne l'active pas.
        bool Click(AutomationElement element)
        {
            try
            {
                if (!IsReachable(element))
                {
                    object scroll;
                    if (element.TryGetCurrentPattern(ScrollItemPattern.Pattern, out scroll)) ((ScrollItemPattern)scroll).ScrollIntoView();
                    if (!Wait(1000, () => IsReachable(element))) return false;
                }
                var r = element.Current.BoundingRectangle;
                Win.Click(window, (int)(r.X + r.Width / 2), (int)(r.Y + r.Height / 2));
                return true;
            }
            catch (ElementNotAvailableException) { return false; }
        }

        bool IsReachable(AutomationElement element)
        {
            var r = element.Current.BoundingRectangle;
            if (r.IsEmpty) return false;
            var center = new System.Windows.Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            for (var parent = TreeWalker.RawViewWalker.GetParent(element); parent != null; parent = TreeWalker.RawViewWalker.GetParent(parent))
            {
                var area = parent.Current.BoundingRectangle;
                object scroll;
                var clips = parent.Current.NativeWindowHandle == window.ToInt32() || parent.TryGetCurrentPattern(ScrollPattern.Pattern, out scroll);
                if (clips && !area.Contains(center)) return false;
                if (parent.Current.NativeWindowHandle == window.ToInt32()) return true;
            }
            return true;
        }

        static bool Until(int milliseconds, Func<bool> ready)
        {
            var watch = Stopwatch.StartNew();
            do
            {
                try { if (ready()) return true; }
                catch (ElementNotAvailableException) { }
                Thread.Sleep(60);
            }
            while (watch.ElapsedMilliseconds < milliseconds);
            return false;
        }
    }

    // Chromium gèle une fenêtre entièrement recouverte : deux pixels visibles suffisent à la garder active.
    public class ParkedWindow
    {
        readonly IntPtr window, above;
        readonly bool wasMinimized;
        readonly Win.Rect original;
        static volatile ParkedWindow current;
        static readonly Dictionary<IntPtr, Win.Rect> lastSeen = new Dictionary<IntPtr, Win.Rect>();

        ParkedWindow(IntPtr window)
        {
            this.window = window;
            current = this;
            wasMinimized = Win.IsIconic(window);
            above = Win.GetWindow(window, 3);
            if (wasMinimized)
            {
                Win.Place(window, Win.Bottom);
                Win.ShowWindow(window, 4);
            }
            Win.GetWindowRect(window, out original);
            lock (lastSeen)
            {
                if (OnScreen(original)) lastSeen[window] = original;
                else original = Home(window, original);
            }
            var hideout = Screens.Hideout(Screens.All(), original.Right - original.Left, original.Bottom - original.Top);
            Win.Move(window, Win.TopMost, hideout.Left, hideout.Top);
        }

        public static ParkedWindow Park(IntPtr window)
        {
            if (Win.GetForegroundWindow() == window) return null;
            return new ParkedWindow(window);
        }

        public bool IsInFront { get { return Win.GetForegroundWindow() == window; } }

        public string Where
        {
            get
            {
                Win.Rect r;
                Win.GetWindowRect(window, out r);
                return Told(r) + (Win.GetForegroundWindow() == window ? " in front" : "") + ", screens " + string.Join(" ", Screens.All().Select(Told));
            }
        }

        static string Told(Win.Rect r) { return r.Left + "," + r.Top + " " + (r.Right - r.Left) + "x" + (r.Bottom - r.Top); }

        public void Restore(bool keepInFront)
        {
            if (current != this) return;
            current = null;
            var front = keepInFront && IsInFront;
            // Déplacer une fenêtre réduite ne change pas l'endroit où elle se rouvrira : on la rouvre d'abord.
            var minimized = Win.IsIconic(window);
            if (minimized) Win.ShowWindow(window, 4);
            Win.Move(window, Win.NotTopMost, original.Left, original.Top);
            if (front && !minimized) return;
            Win.Place(window, above != IntPtr.Zero && Win.IsWindow(above) ? above : Win.Bottom);
            if (wasMinimized || minimized) Win.ShowWindow(window, 7);
        }

        public static void RestoreAny()
        {
            using (new RealPixels()) if (current != null) current.Restore(true);
        }

        public static void Rescue() { Rescue(ClaudeApp.MainWindow()); }

        public static void Rescue(IntPtr window)
        {
            if (window == IntPtr.Zero) return;
            using (new RealPixels())
            lock (lastSeen)
            {
                Win.Rect r;
                if (current != null || Win.IsIconic(window) || !Win.GetWindowRect(window, out r)) return;
                if (OnScreen(r)) lastSeen[window] = r;
                else
                {
                    var home = Home(window, r);
                    Win.Move(window, Win.NotTopMost, home.Left, home.Top);
                }
            }
        }

        static bool OnScreen(Win.Rect r) { return Screens.Shows(Screens.All(), r); }

        static Win.Rect Home(IntPtr window, Win.Rect lost)
        {
            Win.Rect home;
            int width = lost.Right - lost.Left, height = lost.Bottom - lost.Top;
            if (!lastSeen.TryGetValue(window, out home))
            {
                home.Left = Math.Max(0, (Win.GetSystemMetrics(0) - width) / 2);
                home.Top = Math.Max(0, (Win.GetSystemMetrics(1) - height) / 2);
            }
            home.Right = home.Left + width;
            home.Bottom = home.Top + height;
            return home;
        }
    }

    public static class Win
    {
        public static readonly IntPtr TopMost = new IntPtr(-1), NotTopMost = new IntPtr(-2), Bottom = new IntPtr(1);
        const uint NoSize = 1, NoMove = 2, NoActivate = 0x10;

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct Point { public int X, Y; }

        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool IsGUIThread(bool convert);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint from, uint to, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint relation);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int command);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint message, IntPtr w, IntPtr l);

        public static void Activate(IntPtr h)
        {
            SetForegroundWindow(h);
            if (GetForegroundWindow() == h) return;
            // AttachThreadInput échoue sur un thread sans file de messages : cet appel en crée une.
            IsGUIThread(true);
            uint pid;
            var owner = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            var self = GetCurrentThreadId();
            if (!AttachThreadInput(self, owner, true)) return;
            SetForegroundWindow(h);
            AttachThreadInput(self, owner, false);
        }

        delegate bool Visit(IntPtr h, IntPtr data);

        [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder name, int size);

        public static bool HasAppWindow(HashSet<uint> pids)
        {
            var found = false;
            EnumWindows((h, d) =>
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                var name = new System.Text.StringBuilder(64);
                if (pids.Contains(pid) && GetClassName(h, name, 64) > 0 && name.ToString() == "Chrome_WidgetWin_1") found = true;
                return !found;
            }, IntPtr.Zero);
            return found;
        }

        public static void Place(IntPtr h, IntPtr after) { SetWindowPos(h, after, 0, 0, 0, 0, NoSize | NoMove | NoActivate); }

        public static void Move(IntPtr h, IntPtr after, int x, int y) { SetWindowPos(h, after, x, y, 0, 0, NoSize | NoActivate); }

        public static void Click(IntPtr h, int x, int y)
        {
            var p = new Point { X = x, Y = y };
            ScreenToClient(h, ref p);
            var at = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
            PostMessage(h, 0x200, IntPtr.Zero, at);
            Thread.Sleep(30);
            PostMessage(h, 0x201, (IntPtr)1, at);
            Thread.Sleep(40);
            PostMessage(h, 0x202, IntPtr.Zero, at);
        }
    }

    public static class Microphone
    {
        public static bool UsedByClaude()
        {
            try
            {
                IMMDeviceCollection devices;
                if (((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(1, 1, out devices) != 0) return false;
                int count;
                devices.GetCount(out count);
                for (var i = 0; i < count; i++)
                {
                    IMMDevice device;
                    if (devices.Item(i, out device) == 0 && AudioSessions.Of(device).Any(s => s.Active)) return true;
                }
            }
            catch (COMException) { }
            return false;
        }
    }

    class AudioSession
    {
        public bool Active;
        public IAudioMeterInformation Meter;
    }

    static class AudioSessions
    {
        public static List<AudioSession> Of(IMMDevice device)
        {
            var found = new List<AudioSession>();
            var pids = new HashSet<uint>();
            foreach (var p in Process.GetProcessesByName("claude")) using (p) pids.Add((uint)p.Id);

            var id = typeof(IAudioSessionManager2).GUID;
            object raw;
            if (device.Activate(ref id, 23, IntPtr.Zero, out raw) != 0) return found;
            IAudioSessionEnumerator sessions;
            if (((IAudioSessionManager2)raw).GetSessionEnumerator(out sessions) != 0) return found;
            int count;
            sessions.GetCount(out count);
            for (var i = 0; i < count; i++)
            {
                object session;
                if (sessions.GetSession(i, out session) != 0) continue;
                var control = (IAudioSessionControl2)session;
                uint pid;
                int state;
                control.GetProcessId(out pid);
                control.GetState(out state);
                if (pids.Contains(pid)) found.Add(new AudioSession { Active = state == 1, Meter = session as IAudioMeterInformation });
            }
            return found;
        }
    }
}
