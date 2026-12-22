using System;

namespace Visualizer
{
    internal enum Act { Empty, Entrance, Live, Pause, Bow, Break, Exit }
    internal enum StageRoute { Wing, Lift, Rear }
    // The first three values are stored in existing profiles.
    internal enum PerformanceMode { Auto, Vocals, Guitar, Bass, Keytar, Drums, Piano, Violin,
        Tambourine, Acoustic, Banjo, DJ, Saxophone, Harp,
        Cowbell, Maracas, Trumpet, Flute, Trombone, Accordion, Lightstick, DualLightsticks }

    // The audio clock choreographs the dance. The monotonic wall clock still runs
    // during a pause, a device change, or a completely silent curtain call.
    internal sealed partial class Performance
    {
        private const double BowLength = 1.58, CheerLength = 2.25, WaitForNext = 8.0, RestGrace = 0.85;
        public double ArrivalLength { get { return 2.15; } }
        public double ExitLength { get { return 3.6; } }
        public bool Lingering { get; private set; }
        public bool ReturningCrowd { get; private set; }
        public StageRoute Route { get; private set; }
        public StageRoute NextRoute { get; private set; }
        // Direction is relative to the stage, before reflecting the Left layout.
        public int ExitSide { get; private set; }
        public int NextExitSide { get; private set; }
        private bool returningOnStairs;
        public bool SideStairs { get { return State == Act.Exit || (returningOnStairs && Entrance < 1); } }

        public Performance(StageRoute first = StageRoute.Wing, int? choreographySeed = null, int firstExitSide = -1)
        {
            NextRoute = first;
            NextExitSide = firstExitSide < 0 ? -1 : 1;
            dance = new Choreography(choreographySeed);
            TerraceSeed = choreographySeed ?? Guid.NewGuid().GetHashCode();
        }

        public Act State { get; private set; }
        public AudioFrame Sound { get; private set; }
        public double Now { get; private set; }
        public double Age { get { return Now - since; } }
        private SceneMotion scene;
        public double Motion { get { return scene.Strength; } }
        public double SceneBeat { get { return scene.Beat; } }
        public double StageBeat { get { return scene.StageBeat; } }
        partial void UpdateOrbit();
        public double ScenePulse { get { return scene.Pulse; } }
        internal readonly PoseTransition Joints = new PoseTransition();
        // Keep stepping through a rest and the analyzer's 380 ms wake-up.
        // Pausing or ending the song still moves the show out of Live.
        public bool Dancing { get { return State == Act.Live && (Sound.Active || Now - lastSound < RestGrace); } }
        public double Lull { get { return scene.Lull; } }
        public double LullCheer { get { return 0.5 * Lull; } }

        // Give a real pause a quick response, but ride through ordinary gaps
        // between notes. Leave time to lower the hand before a bow or exit.
        internal double LullTarget
        {
            get
            {
                double start, end;
                if (State == Act.Pause || (State == Act.Live && !Dancing))
                {
                    start = lastSound + RestGrace;
                    if (State == Act.Pause) start = Math.Min(start, since);
                    end = lastSound + WaitForNext - CheerLength;
                }
                else if (State == Act.Break && exitAt - since > 2)
                {
                    start = applauseAt + CheerLength;
                    end = exitAt;
                }
                else return 0;
                start = Math.Max(start, arrivalAt + arrivalDuration);
                return Ease((Now - start - .16) / .55) * Ease((end - Now) / .48);
            }
        }
        private Choreography dance;
        internal SoloSchedule Solos = new SoloSchedule();
        internal bool FastPart { get { return Part == PerformanceMode.Guitar || Part == PerformanceMode.Drums ||
            Part == PerformanceMode.Acoustic || Part == PerformanceMode.Banjo || Part == PerformanceMode.DualLightsticks; } }
        public int DanceStyle { get; set; }
        internal int RelayOrder { get; set; }
        // Keep both hands free throughout a pinned routine, even when
        // the singer takes a footwork break or the player pauses.
        internal bool DanceHeadset
        {
            get { return !PlayingInstrument && !DanceOnly &&
                (DanceStyle == (int)DanceRoutine.Prism + 1 || DanceStyle == (int)DanceRoutine.Cascade + 1) &&
                DanceStyles.Level(DanceStyle) <= Skill; }
        }
        internal static bool UsesLightsticks(PerformanceMode part)
        {
            return part == PerformanceMode.Lightstick || part == PerformanceMode.DualLightsticks;
        }
        public bool LightstickSolo { get { return Dancing && UsesLightsticks(Part) && Solos.IsTurn(this); } }
        public double LightstickBeat { get { return LightstickSolo ? Solos.LightstickBeat : 0; } }
        public bool Soloing { get { return LightstickSolo || (Dancing && FastPart && Solos.IsTurn(this)); } }
        public bool DanceSolo { get { return Dancing && !PlayingInstrument && Solos.IsDanceTurn(this); } }
        public int StrokeRate { get { return !Dancing || !FastPart ? 1 : Soloing ? 4 : 2; } }
        public StrokePose Stroke { get { return new StrokePose(Sound.Beats + PhraseOffset, StrokeRate); } }
        // Keep the larger gestures on the exact drawings used by the notes.
        // Fast parts have more frames per beat, including during a solo.
        internal double GestureBeat
        {
            get
            {
                double beat = Sound.Beats + PhraseOffset;
                int rate = StrokeRate;
                return (Math.Floor(beat * rate) + .25 * (rate == 1 ? Pose.Frame : Stroke.Frame)) / rate;
            }
        }
        public DanceRoutine Routine { get { return PlayingInstrument ? dance.Accompaniment : dance.ForStyle(DanceStyle); } }
        internal PlayingStyle StanceAt(int beat)
        {
            return Style == PlayingStyle.Auto ? dance.Stance(MemberId, beat, MemberId + PhraseOffset) : Style;
        }
        public double Energy { get { return Sound.Energy; } }
        public DancePose Pose
        {
            // The instrument part keeps its own chord sequence across dance changes.
            get
            {
                if (DanceSolo) return DancePose.Footwork(Solos.DancePattern, Solos.DanceBeat, PhraseOffset);
                double beat = Sound.Beats + PhraseOffset;
                return PlayingInstrument ? DancePose.At(beat, Routine) : dance.Pose(Sound.Beats, PhraseOffset, DanceStyle, RelayOrder);
            }
        }
        public bool SongEnded { get; private set; }
        // Several tracks can share the stage. Collapse their wardrobe cues
        // into one change after the whole group has disappeared.
        public bool ChangeOutfits { get; private set; }
        private bool outfitQueued;
        public double Applause
        {
            get
            {
                double t = Now - applauseAt;
                return Ease(t / 0.12) * Ease((CheerLength - t) / 1.35);
            }
        }
        public PerformanceMode Mode { get; set; }
        public int Skill { get; set; }
        public int PhraseOffset { get; set; }
        public int MemberId { get; set; }
        internal int TerraceSeed { get; private set; }
        internal bool DanceOnly { get; set; }
        public PlayingStyle Style { get; set; }
        public PerformanceMode Part { get; private set; }
        public double InstrumentMix { get; private set; }
        public bool PlayingInstrument { get { return Part >= PerformanceMode.Guitar; } }
        public bool PlayingGuitar { get { return Part == PerformanceMode.Guitar; } }
        internal bool UsesAmp { get { return PlayingGuitar || Part == PerformanceMode.Bass; } }
        internal bool HasFretboard { get { return GuitarFamily(Part); } }
        private static bool GuitarFamily(PerformanceMode part)
        {
            return part == PerformanceMode.Guitar || part == PerformanceMode.Bass ||
                part == PerformanceMode.Acoustic || part == PerformanceMode.Banjo;
        }
        internal static bool UsesHandedness(PerformanceMode part)
        {
            return GuitarFamily(part) || part == PerformanceMode.Violin;
        }
        public double GuitarMix { get { return PlayingGuitar ? InstrumentMix : 0; } }
        public PerformanceMode Lead { get { return lead.Current; } }
        public bool WearingHeadset { get; private set; }
        public bool Singing
        {
            get { return !DanceOnly && Dancing && Sound.Active && (Mode == PerformanceMode.Vocals || vocalTime >= 0.08); }
        }
        private readonly InstrumentLead lead = new InstrumentLead();
        private PerformanceMode target;
        private double audibleTime, instrumentalTime, musicTime, vocalTime;
        private PerformanceMode Selection
        {
            get { return Progress.CanPerform(Mode, Skill) ? Mode : PerformanceMode.Auto; }
        }
        private double since, lastSound, exitAt;
        private double arrivalAt, arrivalDuration, arrivalFrom;
        private double applauseAt = double.NegativeInfinity;
        private MediaFrame track;
        private double ignoreTailUntil;

        private void Enter(Act state, double age = 0)
        {
            State = state;
            since = Now - age;
        }

        private void ResetPart(bool returning = false)
        {
            audibleTime = instrumentalTime = musicTime = vocalTime = 0;
            WearingHeadset = false;
            lead.Reset();
            target = State != Act.Empty && Selection >= PerformanceMode.Guitar ?
                Selection : PerformanceMode.Vocals;
            if (returning) return;
            Part = target;
            InstrumentMix = PlayingInstrument ? 1 : 0;
        }

        private void StartSong(MediaFrame media)
        {
            // A new title may arrive during a bow or only after a long pause.
            // Never change the look on the way out or on a turnaround.
            if (track.Available && media.Playing && DifferentTrack(media, false))
            {
                if (Lingering) ChangeOutfits = true;
                else outfitQueued = true;
            }
            // Only a complete exit spends a route. On a turnaround, start the
            // shorter trip at the exact current mark and ease back up to speed.
            bool returning = State == Act.Exit;
            if (State == Act.Empty || returning)
            {
                if (!returning)
                {
                    // Recast the side platforms only after a full exit. Repainting,
                    // pausing and gapless track changes keep the same performers.
                    TerraceSeed = unchecked(TerraceSeed + 1);
                    Route = NextRoute;
                    NextRoute = Route == StageRoute.Rear ? StageRoute.Wing : Route + 1;
                    ExitSide = NextExitSide;
                    NextExitSide = -ExitSide;
                }
                returningOnStairs = returning;
                ReturningCrowd = returning || Lingering;
                Lingering = false;
                arrivalFrom = StagePosition;
                arrivalDuration = (returning ? ExitLength : ArrivalLength) * Math.Sqrt(1 - arrivalFrom);
                arrivalAt = Now;
                Enter(Act.Entrance);
            }
            else if (Entrance >= 1) Enter(Act.Live);
            else if (State != Act.Entrance) Enter(Act.Entrance, Now - arrivalAt);
            track = media.Available && media.Playing && !media.Ended ? media : MediaFrame.Empty;
            lastSound = Now;
            dance.Start(Sound);
            Solos.Start(Sound.Beats);
            ResetPart(returning);
        }

        private bool SameSource(MediaFrame media)
        {
            return track.Available && media.Available && track.Source == media.Source &&
                (track.SessionKey == null || media.SessionKey == null || track.SessionKey == media.SessionKey);
        }

        private static bool Changed(string before, string after)
        {
            return !String.IsNullOrEmpty(before) && !String.IsNullOrEmpty(after) && before != after;
        }

        // A paused player can close its media session and reopen the same
        // track under a fresh key. This exception only affects animation.
        private bool Reconnected(MediaFrame media, bool wasActive)
        {
            return (State == Act.Pause || !wasActive) &&
                track.Source == media.Source && !String.IsNullOrEmpty(track.Title) &&
                track.Title == media.Title && track.Artist == media.Artist &&
                Math.Abs(track.Position - media.Position) < 2;
        }

        private bool DifferentTrack(MediaFrame media, bool wasActive)
        {
            return (!SameSource(media) && !Reconnected(media, wasActive)) ||
                Changed(track.Title, media.Title) || Changed(track.Artist, media.Artist) ||
                (track.Duration > 5 && media.Duration > 0 && track.Position >= track.Duration - 1.5 && media.Position < 1);
        }

        public void Update(double seconds, AudioFrame sound, MediaFrame media)
        {
            double dt = seconds - Now;
            Now = seconds;
            bool wasActive = Sound.Active;
            Sound = sound;
            dance.Skill = Skill;
            SongEnded = ChangeOutfits = false;
            AdvanceShow(media, wasActive);
            bool paused = SameSource(media) && media.Paused && !media.Playing;
            scene.Update(this, dt, paused);
            UpdateOrbit();
            if (State != Act.Live && State != Act.Entrance) return;
            if (dt < 0 || dt > 0.5) dt = 0;
            if (!paused)
            {
                dance.Update(sound, dt, State == Act.Entrance);
                Solos.Update(sound);
            }
            // The voice and instrument decisions are independent. Require a
            // short onset, then tolerate softer syllables within the phrase.
            if (paused || !sound.Active || sound.Vocals < (vocalTime >= 0.08 ? 0.35 : 0.55)) vocalTime = 0;
            else vocalTime += dt;
            var mode = Selection;
            if (mode != PerformanceMode.Auto)
            {
                target = mode;
                if (audibleTime > 0) lead.Reset();
                audibleTime = instrumentalTime = musicTime = 0;
            }
            else if (sound.Active && !paused)
            {
                audibleTime += dt;
                lead.Observe(sound.Instruments, dt);
                if (vocalTime >= 0.08)
                {
                    instrumentalTime = musicTime = 0;
                }
                else
                {
                    instrumentalTime += dt;
                    bool musical = sound.HeldTone || sound.BeatConfidence >= AudioAnalyzer.ReliableBeat ||
                        Lead != PerformanceMode.Auto;
                    musicTime = Math.Min(2, Math.Max(0, musicTime + (musical ? dt : -0.5 * dt)));
                }
                // Singing runs independently. An established lead gets a
                // headset vocal. With no usable lead, return to the handheld
                // mic for vocals and the starter guitar for instrumentals.
                if (Skill == 0)
                    target = PerformanceMode.Vocals;
                else if (audibleTime >= 5 && Lead != PerformanceMode.Auto && Progress.CanPerform(Lead, Skill))
                    target = Lead;
                else if (vocalTime >= 0.14 || !Progress.CanPerform(target, Skill))
                    target = PerformanceMode.Vocals;
                else if (instrumentalTime >= 5 && musicTime >= 1)
                    target = PerformanceMode.Guitar;
            }
            if (State != Act.Live || paused || !sound.Active) return;
            if (Part != target && PlayingInstrument)
            {
                InstrumentMix = Math.Max(0, InstrumentMix - dt / 0.3);
                if (InstrumentMix > 0) return;
            }
            Part = target;
            InstrumentMix = PlayingInstrument ? Math.Min(1, InstrumentMix + dt / 0.3) : 0;
            // Keep the boom in place between syllables until the handheld mic returns.
            WearingHeadset = PlayingInstrument && (WearingHeadset || Singing);
        }

        // The group shares the lead's clock, route, transitions and vocal gate.
        // Supporting parts need no extra analyzer or independent song detector.
        public void Follow(Performance conductor, PerformanceMode role, int offset)
        {
            Sound = conductor.Sound;
            Now = conductor.Now;
            State = conductor.State;
            scene = conductor.scene;
            Route = conductor.Route;
            ExitSide = conductor.ExitSide;
            returningOnStairs = conductor.returningOnStairs;
            since = conductor.since;
            arrivalAt = conductor.arrivalAt;
            arrivalFrom = conductor.arrivalFrom;
            arrivalDuration = conductor.arrivalDuration;
            ReturningCrowd = conductor.ReturningCrowd;
            Lingering = conductor.Lingering;
            lastSound = conductor.lastSound;
            applauseAt = conductor.applauseAt;
            vocalTime = conductor.vocalTime;
            Skill = conductor.Skill;
            dance = conductor.dance;
            Solos = conductor.Solos;
            PhraseOffset = offset;
            Mode = role;
            Part = Selection >= PerformanceMode.Guitar ? Selection : PerformanceMode.Vocals;
            InstrumentMix = PlayingInstrument ? 1 : 0;
            WearingHeadset = PlayingInstrument && (Singing || (WearingHeadset && State != Act.Empty && !conductor.SongEnded));
        }

        private void FinishSong(bool reported = false)
        {
            SongEnded = true;
            outfitQueued |= reported || !track.Available;
            // Detection, the bow and the cheer all fit inside one quiet interval.
            // A delayed session report must never buy another eight seconds.
            exitAt = lastSound + WaitForNext;
            double curtain = Math.Min(Now, exitAt - CheerLength);
            // A held pause still gets a farewell bow, without the full
            // end-of-song ovation. A reported end always wins.
            if (reported || State != Act.Pause) applauseAt = curtain;
            // Active can outlast the final audio buffer by about 230 ms.
            // A stale Stop must not hold off continuous new audio forever.
            ignoreTailUntil = Sound.Active ? Now + 0.5 : Now;
            Enter(Act.Bow, Now - Math.Max(arrivalAt + arrivalDuration, curtain));
            AdvanceCurtain();
        }

        private void AdvanceCurtain()
        {
            if (Now >= exitAt + ExitLength)
            {
                Enter(Act.Empty);
                returningOnStairs = false;
                if (outfitQueued)
                {
                    ChangeOutfits = true;
                    outfitQueued = false;
                    // The exit already handled this break. The incoming
                    // title must not advance the same rotation twice.
                    track = MediaFrame.Empty;
                }
                Lingering = true;
                ReturningCrowd = false;
                ResetPart();
            }
            else if (Now >= exitAt && State != Act.Exit) Enter(Act.Exit, Now - exitAt);
            else if (State == Act.Bow && Age >= BowLength) Enter(Act.Break, Age - BowLength);
        }

        private void AdvanceShow(MediaFrame media, bool wasActive)
        {
            AudioFrame sound = Sound;
            bool playing = media.Available && media.Playing && !media.Ended;
            bool between = State == Act.Bow || State == Act.Break || State == Act.Exit;
            if (between) AdvanceCurtain();
            if (State == Act.Empty)
            {
                // An old paused media session is common during unrelated playback.
                if (sound.Active) StartSong(media);
                return;
            }
            if (between)
            {
                // The last buffer can still be audible after Windows reports Stop.
                // Fresh output or resumed playback can pick up the same show.
                if (!sound.Active) ignoreTailUntil = Now;
                else if (playing || Now >= ignoreTailUntil) StartSong(media);
                return;
            }
            // Sparse notes can keep an existing dance going between attacks
            // without treating those gaps as sung or creditable playback.
            if (sound.Active || (Dancing && sound.RecentAudio && !media.Paused)) lastSound = Now;

            bool next = playing && track.Available && DifferentTrack(media, wasActive);
            bool ended = SameSource(media) && media.Ended;
            bool paused = SameSource(media) && media.Paused && !playing;
            if (wasActive && (paused || ended || next)) lastSound = Now;
            if (next && sound.Active)
            {
                // Gapless playback resets the music, never the entrance or the crowd.
                SongEnded = outfitQueued = true;
                applauseAt = Now;
                StartSong(media);
                return;
            }
            if (next || ended)
            {
                FinishSong(true);
                return;
            }
            if (playing)
            {
                if (SameSource(media))
                {
                    if (String.IsNullOrEmpty(media.Title)) media.Title = track.Title;
                    if (String.IsNullOrEmpty(media.Artist)) media.Artist = track.Artist;
                }
                track = media;
            }
            if (paused && !sound.Active)
            {
                if (State != Act.Pause) Enter(Act.Pause);
            }
            if (State == Act.Pause && sound.Active)
            {
                Enter(Entrance < 1 ? Act.Entrance : Act.Live);
            }
            // A disappearing media session is common on pause. Unless the
            // player reports a real end, leave room for the full cheer at 8 s.
            if (Now - lastSound >= WaitForNext - CheerLength)
            {
                FinishSong();
            }
            else if (State == Act.Entrance && Entrance >= 1) Enter(Act.Live);
        }

        public static double Ease(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        // Travel keeps its own clock so a pause or very short track cannot
        // teleport a performer from the wings to the center of the stage.
        public double Entrance
        {
            get
            {
                if (State == Act.Empty) return 0;
                if (Now >= arrivalAt + arrivalDuration) return 1;
                return arrivalFrom + (1 - arrivalFrom) * Ease((Now - arrivalAt) / arrivalDuration);
            }
        }
        public double Departure { get { return State == Act.Exit ? Ease(Age / ExitLength) : 0; } }
        public double StagePosition { get { return Entrance * (1 - Departure); } }
        public double CrowdPosition { get { return StagePosition; } }
        public double Bow
        {
            get
            {
                if (State != Act.Bow) return 0;
                double t = Age / BowLength;
                return Ease(t / 0.32) * Ease((1 - t) / 0.33);
            }
        }

        // Silent command-line demo. The test movie feeds PCM through the live analyzer instead.
        public void Rehearse(double seconds, double? clockTime = null)
        {
            double beats = seconds * 2;
            double pulse = Math.Exp(-5 * (beats % 1));
            // The vocal rehearsal visits all four energy bands at a constant
            // tempo. A manually chosen dance keeps its own style throughout.
            bool medley = Mode == PerformanceMode.Vocals;
            bool playing = seconds < (medley ? 16 : 12);
            Update(clockTime ?? seconds, new AudioFrame {
                Active = playing, Beats = beats, Bpm = 120, Pulse = playing ? pulse : 0,
                Energy = !medley ? 0.4 : beats < 5 ? 0.12 : beats < 13 ? 0.4 : beats < 21 ? 0.6 : 0.9,
                BeatConfidence = playing ? 1 : 0, Vocals = playing && seconds >= 7 ? 0.95 : 0,
                Instruments = seconds < 9 ? DemoLead() : new InstrumentScores(),
                Level = playing ? 0.4 + 0.45 * pulse : 0, Bass = playing ? pulse : 0,
                Mid = playing ? 0.42 + 0.4 * Math.Sin(beats * Math.PI * 3) : 0,
                High = playing ? 0.35 + 0.25 * Math.Cos(beats * Math.PI * 4) : 0
            }, new MediaFrame { Available = true, Playing = playing, Ended = !playing });
        }

        private InstrumentScores DemoLead()
        {
            if (Progress.CanPerform(PerformanceMode.Drums, Skill)) return new InstrumentScores { Drums = 1 };
            if (Progress.CanPerform(PerformanceMode.Keytar, Skill)) return new InstrumentScores { Keytar = 1 };
            if (Progress.CanPerform(PerformanceMode.Bass, Skill)) return new InstrumentScores { Bass = 1 };
            return new InstrumentScores { Guitar = 1 };
        }
    }
}
