using System;
using System.Collections.Generic;

namespace OneLastDrive.Core
{
    public enum Speaker { Cal, June, Kessler, Radio, Saint, Narrator, Bishop, Park }   // Bishop: the Mojave Syndicate's, on the radio (pages 8, 9); Park: the boat, on the radio (the end)

    public sealed class DialogueChoice
    {
        public string Text;
        public float Bond;          // hidden Bond gained by picking this
        public string Next;         // line id to jump to (null = continue)
        public string SetFlag;
    }

    public sealed class DialogueLine
    {
        public string Id;
        public Speaker Who;
        public string Text;
        public float Duration;      // 0 = auto from length
        public float MinBond = -1f; // skipped unless Bond is in range
        public float MaxBond = 999f;
        public string IfFlag, IfNotFlag;
        public string SetFlag;
        public float Bond;          // Bond gained just by hearing this line
        public string Next;
        public List<DialogueChoice> Choices;
        public string Action;       // "constellation:Lyra", "stop", "photo"... for the view

        /// <summary>How long the line stays: its own Duration, or as long as its words take to read, and never shorter
        /// than its voiced clip with a breath after it (Voicing).</summary>
        public float AutoDuration =>
            MathX.Max(Duration > 0f ? Duration : MathX.Clamp(1.4f + Text.Length * 0.055f, 2f, 7f), Voicing.Length(Who, Text) + 0.4f);
    }

    public sealed class Conversation
    {
        public string Id;
        public bool Interruptible = true;   // barks can't cut in when false
        public bool HoldCar;                // an overlook talk: the car stays parked until it ends
        public List<DialogueLine> Lines = new List<DialogueLine>();

        public Conversation(string id) { Id = id; }

        public Conversation Say(Speaker who, string text, float minBond = -1f, float maxBond = 999f, string id = null)
        {
            Lines.Add(new DialogueLine { Id = id, Who = who, Text = text, MinBond = minBond, MaxBond = maxBond });
            return this;
        }

        public Conversation Line(DialogueLine l) { Lines.Add(l); return this; }

        public Conversation Ask(Speaker who, string text, params DialogueChoice[] choices)
        {
            Lines.Add(new DialogueLine { Who = who, Text = text, Choices = new List<DialogueChoice>(choices) });
            return this;
        }

        public Conversation Act(string action, Speaker who, string text, string id = null)
        {
            Lines.Add(new DialogueLine { Id = id, Who = who, Text = text, Action = action });
            return this;
        }

        public static DialogueChoice Choice(string text, float bond, string next = null, string flag = null) =>
            new DialogueChoice { Text = text, Bond = bond, Next = next, SetFlag = flag };
    }

    /// <summary>
    /// Short lines for things that happen in battle: June shouting where the bikes are, Cal
    /// grunting at a big ram. Each key has lines per Bond tier; she gets warmer as Bond grows.
    /// </summary>
    public sealed class BarkBank
    {
        private readonly Dictionary<string, List<DialogueLine>> _lines = new Dictionary<string, List<DialogueLine>>();
        private readonly Dictionary<string, float> _cooldownUntil = new Dictionary<string, float>();
        private readonly Dictionary<string, int> _cursor = new Dictionary<string, int>();

        public BarkBank Add(string key, Speaker who, string text, float minBond = -1f, float maxBond = 999f)
        {
            if (!_lines.TryGetValue(key, out var list)) _lines[key] = list = new List<DialogueLine>();
            list.Add(new DialogueLine { Who = who, Text = text, MinBond = minBond, MaxBond = maxBond });
            return this;
        }

        public bool Has(string key) => _lines.ContainsKey(key);

        /// <summary>Drops a speaker's lines: on page 1 June says nothing at all (docs/STORY.md).</summary>
        public BarkBank Without(Speaker who)
        {
            foreach (var list in _lines.Values) list.RemoveAll(l => l.Who == who);
            return this;
        }

        /// <summary>Every line in the bank (tools/voices dumps them to be voiced).</summary>
        public IEnumerable<DialogueLine> All
        {
            get { foreach (var list in _lines.Values) foreach (var l in list) yield return l; }
        }

        /// <summary>Picks the next eligible line for the key, rotating so lines don't repeat back to back.</summary>
        public DialogueLine Pick(string key, float bond, float now, float cooldown)
        {
            if (!_lines.TryGetValue(key, out var list) || list.Count == 0) return null;
            if (_cooldownUntil.TryGetValue(key, out float until) && now < until) return null;
            _cursor.TryGetValue(key, out int c);
            for (int i = 0; i < list.Count; i++)
            {
                var l = list[(c + i) % list.Count];
                if (bond < l.MinBond || bond > l.MaxBond) continue;
                _cursor[key] = (c + i + 1) % list.Count;
                _cooldownUntil[key] = now + cooldown;
                return l;
            }
            return null;
        }

        public void ResetCooldowns() { _cooldownUntil.Clear(); }
    }

    /// <summary>
    /// Plays conversations line by line while you drive. Choices stay up for a few seconds and fall
    /// back to the first option, so talking never stops the car (except at an overlook).
    /// </summary>
    public sealed class DialogueRunner
    {
        public const float ChoiceTimeout = 9f;

        private readonly Queue<(Conversation conv, int priority)> _queue = new Queue<(Conversation, int)>();
        public Conversation Current { get; private set; }
        public DialogueLine CurrentLine { get; private set; }
        public float LineTime { get; private set; }
        public bool AwaitingChoice => CurrentLine != null && CurrentLine.Choices != null && CurrentLine.Choices.Count > 0 && !_choiceMade;
        public DialogueLine Bark { get; private set; }
        public float BarkTime { get; private set; }

        private int _index;
        private bool _choiceMade;
        private float _choiceShownTime;

        public Func<float> GetBond;
        public Action<float, string> AddBond;   // (amount, reason)
        public Action<string> SetFlag;
        public Func<string, bool> HasFlag;
        public Action<SimEvent> Emit;

        public bool Busy => Current != null || _queue.Count > 0;

        public void Play(Conversation c, bool interrupt = false)
        {
            if (c == null) return;
            if (interrupt || Current == null) { _queue.Clear(); Start(c); }
            else _queue.Enqueue((c, 0));
        }

        public void PlayBark(DialogueLine line)
        {
            if (line == null) return;
            if (Current != null && !Current.Interruptible) return;
            Bark = line;
            BarkTime = 0f;
            Emit?.Invoke(new SimEvent(SimEventType.Line, default, line.AutoDuration, (int)line.Who, line.Text));
        }

        private void Start(Conversation c)
        {
            Current = c;
            _index = -1;
            Advance(null);
        }

        private void Advance(string jumpTo)
        {
            if (Current == null) return;
            if (jumpTo != null)
            {
                int target = Current.Lines.FindIndex(l => l.Id == jumpTo);
                _index = target >= 0 ? target - 1 : _index;
            }
            while (true)
            {
                _index++;
                if (_index >= Current.Lines.Count) { End(); return; }
                var l = Current.Lines[_index];
                float bond = GetBond != null ? GetBond() : 0f;
                if (bond < l.MinBond || bond > l.MaxBond) continue;
                if (l.IfFlag != null && (HasFlag == null || !HasFlag(l.IfFlag))) continue;
                if (l.IfNotFlag != null && HasFlag != null && HasFlag(l.IfNotFlag)) continue;
                Show(l);
                return;
            }
        }

        private void Show(DialogueLine l)
        {
            CurrentLine = l;
            LineTime = 0f;
            _choiceMade = false;
            _choiceShownTime = 0f;
            if (l.SetFlag != null) SetFlag?.Invoke(l.SetFlag);
            if (l.Bond > 0f) AddBond?.Invoke(l.Bond, "line");
            Emit?.Invoke(new SimEvent(SimEventType.Line, default, l.AutoDuration, (int)l.Who, l.Text));
            if (l.Choices != null && l.Choices.Count > 0)
                Emit?.Invoke(new SimEvent(SimEventType.Choices, default, ChoiceTimeout, l.Choices.Count, l.Text));
        }

        private void End()
        {
            string id = Current?.Id;
            Current = null;
            CurrentLine = null;
            Emit?.Invoke(new SimEvent(SimEventType.ConversationEnd, default, 0, 0, id));
            if (_queue.Count > 0) Start(_queue.Dequeue().conv);
        }

        public void Choose(int index)
        {
            if (!AwaitingChoice) return;
            var choices = CurrentLine.Choices;
            index = MathX.Clamp(index, 0, choices.Count - 1);
            var ch = choices[index];
            _choiceMade = true;
            if (ch.Bond > 0f) AddBond?.Invoke(ch.Bond, "choice");
            if (ch.SetFlag != null) SetFlag?.Invoke(ch.SetFlag);
            Emit?.Invoke(new SimEvent(SimEventType.ChoiceMade, default, ch.Bond, index, ch.Text));
            // Cal says the answer you picked before the talk goes on (owner, 15 Dec 2026: "with all sub scenes and
            // voices"): a line of his own, not in the conversation, that then carries on where the choice would have.
            if (Voicing.Said(ch.Text)) Show(new DialogueLine { Who = Speaker.Cal, Text = ch.Text, Next = ch.Next });
            else Advance(ch.Next);
        }

        /// <summary>Skips ahead to the next line (tap to continue).</summary>
        public void Skip()
        {
            if (Current == null || AwaitingChoice) return;
            Advance(CurrentLine?.Next);
        }

        public void Stop()
        {
            _queue.Clear();
            if (Current != null) End();
            Bark = null;
        }

        public void Tick(float dt)
        {
            if (Bark != null)
            {
                BarkTime += dt;
                if (BarkTime > Bark.AutoDuration) Bark = null;
            }
            if (Current == null || CurrentLine == null) return;
            LineTime += dt;
            if (AwaitingChoice)
            {
                _choiceShownTime += dt;
                if (_choiceShownTime > ChoiceTimeout) Choose(0);
                return;
            }
            if (LineTime >= CurrentLine.AutoDuration) Advance(CurrentLine.Next);
        }
    }
}
