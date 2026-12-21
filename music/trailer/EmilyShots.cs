using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visualizer
{
    internal sealed partial class LiveTrailer
    {
        void Meter(Graphics g, int x, int y, int spacing, int max, int hue)
        {
            for (int i=0;i<15;i++)
            {
                int height = 5 + R(Spectrum(i)*max);
                int tone = i < 6 ? hue : i < 10 ? Paper : Gold;
                for (int side=-1;side<=1;side+=2)
                    Box(g,tone,960+side*(x+i*spacing)-spacing/3,y-height/2,spacing*2/3,height);
            }
        }

        void Marker(Graphics g,int x,int y,double cue)
        {
            double v = (t-cue+.15)/.34;
            if (v>=0 && v<1)
                for (int i=0;i<9;i++)
                {
                    double angle = Math.PI*2*i/9;
                    double radius = 44+104*Pop(v);
                    Star(g,x+R(Math.Cos(angle)*radius),y+R(Math.Sin(angle)*radius),
                        R(32*(1-v)),i%2==0 ? Gold : Mint);
                }
            Pointer(g,x,y,controller.Pressed>=0 ? 4 : 5);
        }

        void PowerChords(Graphics g)
        {
            Box(g,Ink,0,0,W,H,149);
            double phase = 16+tick;
            bool drum = phase>=22;
            // Lead on the left and the kit on the right. Let the final
            // two counts of the phrase belong entirely to the drummer.
            double z = drum ? 14.3-.71*(phase-22) : 12.36+.25*(phase-16);
            int dx = drum ? -530 : 687+R(16*(phase-16));
            Venue(g,10,75,z,960+dx,H+R(16*z),true);
            Confetti(g,.53,false);
        }

        void EmilyLogo(Graphics g, int y, double zoom)
        {
            int w=R(1330*zoom), h=R(w*66.0/448);
            int left=(W-w)/2;
            Image(g,logo,left-59,y-h/2,w,h);
            int x=left+w-76;
            Poly(g,Ink,new Point(x+24,y-72),new Point(x+195,y-72),new Point(x+155,y+45),new Point(x-16,y+45));
            Poly(g,Gold,new Point(x+31,y-62),new Point(x+181,y-62),new Point(x+148,y+33),new Point(x-2,y+33));
            Type(g,"1.0",x+87,y-44,74,Paper);
            Star(g,left-43,y-59,R(37+16*hit),Gold);
            Star(g,x+150,y-76,R(28+22*hit),Mint);
        }

        void HomeDesktop(Graphics g)
        {
            int floor=H-bar.Height;
            if (b<8)
            {
                // The first click lands inside the music site. The overlay
                // has no play button of its own when this soloist arrives.
                Box(g,Ink,0,0,W,H,30);
                Venue(g,4,5,3.4,1465,floor,false);
                double settle=Ease((b-1.3)/5);
                double scale=1.23-.22*settle;
                int x=87, y=R(174+32*settle);
                ExternalPlayer(g,x,y,scale,true);
                int start=1184-R(45*settle);
                Type(g,"Hit play",start,188,136,Paper,false);
                Type(g,"in your app.",start-12,328,111,Mint,false);
                Box(g,Pink,start,468,R(265*Pop((filmBeat-.34)/1.25)),9);
                if (b<5.2)
                {
                    double reach=Ease((filmBeat-.14)/1.36);
                    int cx=x+R(368*scale+312*(1-reach)+74*Ease((b-.65)/2.2));
                    int cy=y+R(329*scale+84*(1-reach)+592*Ease((b-.89)/4.2));
                    Marker(g,cx,cy,2*Beat);
                }
            }
            else if (b<16)
            {
                Venue(g,4,5,3.89+.45*Ease(tick/8),960,floor,true);
                EmilyLogo(g,191,1-.21*(1-Pop(tick/1.04))+.008*hit);
                Type(g,"A live show on your Windows taskbar",960,336,70,Paper);
                Meter(g,225,503,16,77,Mint);
                Type(g,"EMILY    /    RONAN",960,485,40,Gold,true,true);
            }
            else if (b<24)
            {
                Box(g,Ink,0,0,W,H,66);
                Venue(g,8,46,4.82+.28*Ease(tick/8),960,floor,true);
                Type(g,"Any audio on your PC",960,98,121,Paper);
                Type(g,"YouTube   /   Spotify   /   Apple Music   /   Local files",960,249,57,Mint,true,true);
                Meter(g,696,141,12,104,Pink);
            }
            else
            {
                Box(g,Ink,0,0,W,H,64);
                double z=4.11;
                Venue(g,9,60,z,1404,floor,false);
                Type(g,"YouTube plays the song.",960,76,100,Paper);
                Type(g,"Taskbar Live follows the beat.",960,194,89,Mint);
                ExternalPlayer(g,81,381,.93,false);
                for(int j=0;j<15;j++)
                {
                    int h=R(6+85*Spectrum(j));
                    Box(g,j<5 ? Pink : j<10 ? Gold : Mint,864+j*11,568-h/2,7,h);
                }
            }
            g.DrawImageUnscaled(bar,0,floor);
        }

        void CrowdRemote(Graphics g)
        {
            Box(g,Ink,0,0,W,H,89);
            int floor=H-bar.Height;
            double zoom=Ease((filmBeat-58)/2.36);
            double z=6.72+.44*zoom;
            int left=R(563-z*RequestState.Anchor(60));
            Venue(g,9,60,z,left+z*512,floor,false);
            g.DrawImageUnscaled(bar,0,floor);
            Type(g,"Control your player from the crowd",960,78,87,Paper);
            Type(g,"For apps with Windows media controls",960,193,53,Mint,true,true);
            ExternalPlayer(g,1055,321,.954,false);
            if (controller.Lift>.65)
            {
                int y=floor-R(z*71);
                Type(g,song.Playing ? "Pause" : "Play",563,y,68,Gold);
            }
            Marker(g,left+R(cursor.X*z),floor+R((cursor.Y-128)*z),t<29.5 ? 62*Beat : 64*Beat);
        }

        void EmilyFinale(Graphics g)
        {
            double u=b-114;
            Venue(g,10,75,3+1.48*(1-Pop(u/2.9)),960,H-bar.Height,true);
            g.DrawImageUnscaled(bar,0,H-bar.Height);
            EmilyLogo(g,212,1+.009*hit);
            Type(g,"Your music. Your concert.",960,349,89,Paper);
            Type(g,"github.com/meijinsan/TaskbarLive",960,473,55,Mint,true,true);
            Type(g,"“Emily” by Ronan  /  Chiptune arrangement",960,62,39,Gold,true,true);
            Meter(g,530,493,15,53,Pink);
            Confetti(g,.83*(1-Ease((u-6)/3.7)),true);
        }

        void EmilyFrame()
        {
            // Each cut follows the same arrangement. Only the set, casting
            // and camera change. The three controls appear in a single shot.
            int edit = b<8 ? 0 : b<16 ? 8 : b<24 ? 16 : b<32 ? 24 : b<40 ? 32 :
                b<48 ? 40 : b<56 ? 48 : b<64 ? 56 : b<72 ? 64 : b<80 ? 72 :
                b<88 ? 80 : b<96 ? 88 : b<104 ? 96 : b<114 ? 104 : 114;
            bool wipe=edit==8 || edit==40 || edit==48 || edit==56 || edit==72;
            if (wipe && lastScene!=edit)
                using (var copy=Graphics.FromImage(outgoing)) copy.DrawImageUnscaled(frame,0,0);
            lastScene=edit;
            using(var g=Graphics.FromImage(frame))
            {
                g.InterpolationMode=InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=PixelOffsetMode.Half;
                Image(g,sky.Draw(t,.14+.86*Ease(b/75)),0,0,W,H);
                switch(edit)
                {
                    case 0: case 8: case 16: case 24: HomeDesktop(g); break;
                    case 32:
                        Box(g,Ink,0,0,W,H,215);
                        Venue(g,SpecialStages.Jazz,3,7.58+.21*Ease(tick/8),960,H-14,true);
                        break;
                    case 40: Wardrobe(g); break;
                    case 48: Lineup(g); break;
                    case 56: CrowdRemote(g); break;
                    case 64: Career(g); break;
                    case 72: InstrumentsShot(g); break;
                    case 80:
                        Box(g,Ink,0,0,W,H,163);
                        Venue(g,SpecialStages.Islands,75,6.5+.25*Ease(tick/8),960,H,true);
                        Type(g,"Move together",960,69,103,Paper);
                        Meter(g,449,116,16,90,Mint);
                        break;
                    case 88:

                        PowerChords(g);
                        break;
                    case 96:
                        Box(g,Ink,0,0,W,H,144);
                        Venue(g,SpecialStages.Terrace,75,7.02+.34*Ease(tick/8),960,H,true);
                        Confetti(g,.55,false);
                        break;
                    case 104:
                        Box(g,Ink,0,0,W,H,145);
                        Venue(g,SpecialStages.Orbit,75,7,960,H,true);
                        break;
                    case 114: EmilyFinale(g); break;
                }
                if (wipe) Cut(g,(b-edit)*1.21,edit==40 ? 4 : edit==56 ? 2 : 1);
                if (edit==32 || edit==64 || edit==104 || edit==114)
                    Box(g,edit==32 ? Gold : Paper,0,0,W,H,R(120*(1-Ease((b-edit)/.42))));
                if (t>59.63) Box(g,0,0,0,W,H,R(255*Ease((t-59.63)/.34)));
            }
        }
    }
}
