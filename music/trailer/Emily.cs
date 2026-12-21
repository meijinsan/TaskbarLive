using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visualizer
{
    internal sealed partial class LiveTrailer
    {
        // Two beats before playback, then two beats of pause near the middle.
        // The same title, session and audio clock survive every camera cut.
        static readonly double[] EmilyStills = {
            .08,.89,1.3,2.54,4.27,4.88,6.3,8.13,8.93,11.71,
            12.34,13.75,15.78,16.23,17.6,19.54,20.81,21.43,22.73,24.05,
            25.92,27.08,27.61,28.77,29.01,29.49,29.98,30.25,31.71,32.46,
            33.45,34.28,35.4,37.24,38.75,39.53,40.45,41.28,42.9,43.39,
            45.9,47.4,50.35,50.65,51.28,52.36,53.99,55.02,56.89,59.35
        };
        int orbitFrames;
        bool verifiedPause, verifiedResume;
        double filmBeat;
        Bitmap sleeve;

        byte[] bands;
        int row, commands;
        RequestState controller;
        readonly Roster eclipse = new Roster();
        readonly Roster closer = new Roster();
        readonly int[] outfitsIn = { 24, 29, 17, 34 }, outfitsOut = { 25, 18, 27, 31 };

        double Spectrum(int k) { return bands[row+k] / 255.0; }
        double Range(int lo, int hi)
        {
            double sum = 0;
            for (int i = lo; i < hi; i++) sum += Spectrum(i);
            return sum / (hi-lo);
        }

        void ClickAt(int frameIndex, int cue)
        {
            if (frameIndex == cue - 7 && !controller.Press(cursor) ||
                frameIndex == cue - 1 && !controller.Release(cursor))
                throw new InvalidOperationException("Missed button at " + cue);
        }

        void PrepareEmily()
        {
            bands = File.ReadAllBytes(Film + ".bands");
            if (bands.Length != 60 * Fps * 15) throw new InvalidDataException("Expected one spectrum per frame.");
            Dress(duet, 26, 25);
            Dress(trio, 30, 31, 32);
            Dress(eclipse, 29, 18, 28, 19, 22);
            Dress(closer, 0, 33, 34, 35, 16);
            foreach (var idol in trio.Idols) idol.Dance = (int)DanceRoutine.Cascade + 1;
            for (int i = 0; i < 5; i++)
                eclipse.Idols[i].SetModel(group.Roles[i], i == 3 ? 4 : 2);
            eclipse.Idols[1].InstrumentColor = Idol.Fabrics.FromRgb(0x49faff);
            eclipse.Idols[3].InstrumentColor = Idol.Fabrics.FromRgb(0xfa204f);
            closer.Idols[1].InstrumentColor = Idol.Fabrics.FromRgb(0xff3fbc);
            group.Idols = eclipse.Idols;

            song.Title = "Emily";
            song.Artist = "Ronan";
            song.Source = "YouTube Music";
            song.Duration = 124*Beat;
            controller = new RequestState((action, player) => {
                if (action != Transport.PlayPause || player.Playing != (commands==0)
                    || player.Title != song.Title || player.SessionKey != song.SessionKey)
                    throw new InvalidOperationException("Unexpected playback command.");
                commands++;
            });
            sleeve = DrawSleeve();
            for (int i=0; i<5; i++)
                closer.Idols[i].Dance = i%2==0 ? 4 : 8;
        }

        void AdvanceEmily(int frameIndex)
        {
            t = frameIndex / (double)Fps;
            row = 15 * frameIndex;
            filmBeat = t / Beat;
            bool started = filmBeat>=2;
            bool pause = filmBeat>=62 && filmBeat<64;
            bool ended = filmBeat>=124;
            bool on = started && !pause && !ended;
            b = Math.Max(0,filmBeat-2-2*Clamp((filmBeat-62)/2));
            hit = on ? Math.Exp(-5.6*(b-Math.Floor(b))) : 0;
            tick = b%8;
            song.Playing = on;
            song.Paused = !started || pause;
            song.CanPlay = !on;
            song.CanPause = on;
            song.Ended = ended;
            song.Position = b*Beat;
            double low=Range(0,4), mid=Range(4,10), high=Range(10,15);
            var sound = new AudioFrame {
                Active=on,RecentAudio=on,Beats=Math.Min(120,b),Bpm=128,BeatConfidence=on ? 1:0,
                Pulse=hit,Bass=low,High=high,Mid=mid,Level=(low+high+mid)/3,
                Energy=on ? Clamp(.41*(high+mid)+(b<32 ? .29 : b<64 ? .05 : .51)) : 0,
                Vocals=on && mid>.31 && b%4<3.45 ? .88:0
            };
            show.Update(t,sound,song);
            if (frameIndex==1765) verifiedPause=show.State==Act.Pause;
            if (frameIndex==1830) verifiedResume=show.State==Act.Live;
            if (b>=104 && b<114)
            {
                if (show.State!=Act.Live || show.OrbitCall || show.OrbitWalk>0)
                    throw new InvalidOperationException("Unwanted curtain call on the turntable.");
                orbitFrames++;
            }

            bool early = b<24, duetScene = b>=32 && b<40;
            bool career = b>=64 && b<72;
            bool relay = b>=80 && b<88, terrace = b>=96 && b<104;
            group.Count = early ? 1 : duetScene ? 2 : relay ? 3 : terrace ? 4 :
                career && b<68 ? (b<66 ? 2 : 3) : 5;
            group.Idols = early || (career && b<68) ? debut.Idols : duetScene ? duet.Idols :
                relay ? trio.Idols : terrace ? quartet.Idols : b>=104 ? closer.Idols : eclipse.Idols;
            bool dance = group.Count<3 || relay || terrace || b>=104;
            group.Roles[1] = dance ? PerformanceMode.Vocals : PerformanceMode.Guitar;
            group.Roles[2] = dance ? PerformanceMode.Vocals : PerformanceMode.Bass;
            group.Roles[3] = dance ? PerformanceMode.Vocals : PerformanceMode.Drums;
            group.Roles[4] = dance ? PerformanceMode.Vocals : PerformanceMode.Keytar;
            stage.Band.Bind(show,group);
            stage.Requests = controller;

            if (filmBeat>=58 && filmBeat<68)
            {
                double hover=Ease((filmBeat-58.03)/1.78), raise=Ease((filmBeat-60.18)/.91);
                double leave=Ease((filmBeat-65.36)/2.13);
                cursor = new Point(RequestState.Anchor(60)+R(91*(1-hover)+4+123*leave),
                    R(37+74*hover-19*raise-49*leave));
                controller.Update(R(t*1000),60,show.State,cursor,song);
                ClickAt(frameIndex,1744);
                ClickAt(frameIndex,1800);
            }
            else controller.Dismiss();
        }

        void CheckEmily()
        {
            if (!verifiedPause || !verifiedResume || commands!=2 || orbitFrames<280 ||
                show.State!=Act.Break && show.State!=Act.Bow)
                throw new InvalidDataException("Check pause, resume, Orbit and bow cues.");
            Console.WriteLine("Single session. Pause + resume. {0} live Orbit frames. Final bow.",orbitFrames);
        }

        // A small original landscape for the illustrative player window.
        static Bitmap DrawSleeve()
        {
            var art = new Bitmap(96,96);
            using(var g=Graphics.FromImage(art))
            {
                using(var bg=new LinearGradientBrush(new Rectangle(0,0,96,75),C(0x15194a),C(0xff865e),90f))
                    g.FillRectangle(bg,0,0,96,75);
                for(int i=0; i<46; i++) Box(g,Paper,i*59%96,i*89%43,1,1,88+i*7%166);
                for(int y=-16;y<=16;y++)
                {
                    int dx=R(Math.Sqrt(256-y*y));
                    Box(g,0xffdfa4,56-dx,51+y,dx*2+1,1);
                }
                for (int i=0;i<96;i++)
                {
                    int h=60+R(5*Math.Sin(i*.163)+6*Math.Sin(i*.06)+2*Math.Cos(i*.23));
                    Box(g,0x674376,i,h,1,96-h);
                    h=R(70+6*Math.Sin(i*.068-2)+Math.Sin(i*.46));
                    Box(g,0x302959,i,h,1,96-h);
                    h=R(80-8*Math.Cos(i*.075)-1.9*Math.Sin(i*.18));
                    Box(g,0x11132f,i,h,1,96-h);
                }
                for(int j=0;j<11;j++)
                {
                    int x=2+j*14%94, y=78-R(8*Math.Cos(x*.075)), h=6+(x*3)%17;
                    for(int k=0;k<h;k++)
                        Box(g,0x11132f,x-k/5,y-h+k,1+2*(k/5),3);
                }
                Star(g,27,19,10,0xffda91);
            }
            return art;
        }

        static void Disc(Graphics g, int c, int x, int y, int radius)
        {
            using(var fill=new SolidBrush(C(c)))
                g.FillEllipse(fill,x-radius,y-radius,radius*2,radius*2);
        }

        // Separate player window, with the source name, artist, moving time
        // counter and playback state always tied to the same scripted player.
        void ExternalPlayer(Graphics g, int x, int y, double size, bool intro)
        {
            var saved=g.Save();
            g.TranslateTransform(x,y);
            g.ScaleTransform((float)size,(float)size);
            Box(g,Ink,10,16,810,396,168);
            Box(g,0x9290ae,0,0,810,396);
            Box(g,0x101018,3,3,804,390);
            Box(g,0x24232e,3,3,804,78);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Disc(g,0xff003d,47,41,24);
            Disc(g,Paper,47,41,17);
            Disc(g,0xff003d,47,41,15);
            Poly(g,Paper,new Point(42,33),new Point(55,41),new Point(42,49));
            Type(g,"YouTube Music",88,25,39,Paper,false,true);
            Box(g,0xb0b0c5,650,42,18,2);
            Box(g,0xb0b0c5,704,32,18,18);
            Box(g,0x24232e,706,34,14,14);
            using(var pen=new Pen(C(0xb0b0c5),2))
            {
                g.DrawLine(pen,764,33,780,49); g.DrawLine(pen,764,49,780,33);
            }
            g.SmoothingMode=SmoothingMode.None;
            Image(g,sleeve,32,110,250,250);
            Type(g,"Emily",323,115,72,Paper,false,true);
            Type(g,"Ronan",325,195,41,0xc7c5d6,false,true);
            Box(g,0x464653,326,264,444,6);
            int progress=R(444*song.Position/song.Duration);
            Box(g,0xff174e,326,264,progress,6);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            Disc(g,0xff174e,326+progress,267,8);
            Disc(g,Paper,366,329,39);
            if (song.Playing)
            {
                Box(g,0x13121c,352,312,10,34);
                Box(g,0x13121c,370,312,10,34);
            }
            else Poly(g,0x15141c,new Point(356,310),new Point(385,329),new Point(356,348));
            Type(g,"0:"+((int)song.Position).ToString("00"),438,313,38,Paper,false,true);
            if (song.Playing)
            {
                for(int j=0;j<15;j++)
                {
                    int h=R(6+50*Spectrum(j));
                    Box(g,j<7 ? 0xff345c : 0xff85ae,584+12*j,329-h/2,8,h);
                }
            }
            else if (!intro) Type(g,"Paused",675,312,37,0xff9ab4,true,true);
            g.Restore(saved);
        }
    }
}
