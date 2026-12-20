using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Visualizer
{
    // Original desktop wallpaper for the film. All geometry is drawn at native
    // pixel size. The skyline is fixed while clouds and the last train drift by.
    internal sealed class TrailerSkyline : IDisposable
    {
        private const int W = 640, H = 360;
        private readonly int[] pixels = new int[W * H];
        private readonly int[] cloudLight = new int[H];
        private readonly Bitmap frame = new Bitmap(W, H, PixelFormat.Format32bppRgb);
        private double time, dark;
        public void Dispose() { frame.Dispose(); }

        private static int Round(double v) { return (int)Math.Round(v); }
        private static int Random(int seed)
        {
            unchecked
            {
                uint s = (uint)(seed * 397) + 12345;
                s = (s ^ (s >> 16)) * 0x7feb352du;
                s = (s ^ (s >> 15)) * 0x846ca68bu;
                return (int)((s ^ (s >> 16)) & 0x7fffffff);
            }
        }

        private static int Mix(int c, int d, double t)
        {
            int a = (int)(Math.Max(0, Math.Min(1, t)) * 256), b = 256 - a;
            return ((((c & 0xff00ff) * b + (d & 0xff00ff) * a) >> 8) & 0xff00ff) |
                ((((c & 0xff00) * b + (d & 0xff00) * a) >> 8) & 0xff00);
        }
        private int Tint(int dusk, int night) { return Mix(dusk, night, dark); }
        private void Rect(int x, int y, int width, int height, int color)
        {
            int minX = Math.Max(0, x), maxX = Math.Min(W, x + width);
            for (int j = Math.Max(0, y); j < Math.Min(H, y + height); j++)
            for (int k = W*j + minX; k < W*j + maxX; k++) pixels[k] = color;
        }
        private void Dot(int x, int y, int ink, double alpha = 1)
        {
            if ((uint)x >= W || (uint)y >= H) return;
            int p = y*W + x;
            pixels[p] = alpha >= 1 ? ink : Mix(pixels[p], ink, alpha);
        }
        private void Glow(int x, int y, int r, int color, double a)
        {
            for (int v = -r; v <= r; v++)
            for (int u = -r; u <= r; u++)
            {
                double w = 1 - (double)(u*u + v*v)/(r*r);
                if (w > 0) Dot(x + u, y + v, color, w*w*a);
            }
        }
        private static readonly int[] stops = { 0, 75, 134, 168, 197, 216, 236, 258, 320 };
        private static readonly int[] dusk = { 0x080e30, 0x171d50, 0x333776, 0x70559b, 0xbd679d,
            0xe87d99, 0xffb27b, 0xffdca3, 0xb57a9a };
        private static readonly int[] night = { 0x060921, 0x0e1441, 0x1e235d, 0x303489, 0x5252a2,
            0x775abc, 0xbe68b0, 0xf37797, 0x7756b6 };

        private void Sky()
        {
            for (int y = 0, i = 0; y < H; y++)
            {
                if (i < stops.Length - 2 && y > stops[i+1]) i++;
                int a = Tint(dusk[i], night[i]), b = Tint(dusk[i+1], night[i+1]);
                double t = (y - stops[i]) / (double)(stops[i+1] - stops[i]);
                int color = Mix(a, b, t);
                cloudLight[y] = color;
                double haze = Math.Max(0, 1 - Math.Abs(y - 244)/140.0);
                int east = Mix(color, Tint(0xff9165, 0xbc5bff), 0.36*haze*haze);
                int west = Mix(color, Tint(0x243b92, 0x008cd8), haze*0.58);
                for (int x = 0; x < W; x += 2)
                {
                    double u = Math.Max(0, 1 - Math.Abs(x - 170)/300.0);
                    double v = Math.Max(0, (x - 270)/370.0);
                    int shade = Mix(Mix(color,east,u*u),west,v);
                    pixels[y*W+x] = pixels[y*W+x+1] = shade;
                }
            }

            for (int i = 1; i < 265; i++)
            {
                int seed = Random(i * 51);
                int x = seed % W, y = seed / W % 204;
                double p = 0.5 + 0.5 * Math.Sin(i + time * (0.7 + i%5*0.23));
                double a = (0.26 + 0.74*p) * Math.Min(1, (202 - y)/76.0);
                int ink = i%4 == 0 ? 0xffd2d7 : 0xbaebff;
                Dot(x, y, ink, a*(i%4 == 1 ? 0.95 : 0.56));
                if (i%15 != 1 || Math.Abs(x-320) < 147) continue;
                Glow(x, y, 6, 0x76aaff, 0.19*a);
                Dot(x-1, y, ink, a*0.58); Dot(x+1, y, ink, a*0.58);
                Dot(x, y-1, ink, a*0.78); Dot(x, y+1, ink, a*0.78);
                Dot(x, y-2, ink, a*0.31); Dot(x, y+2, ink, a*0.31);
                Dot(x, y, 0xffffff, a);
            }
            const int mx = 565, my = 55;
            Glow(mx,my,56,0x628eff,0.11);
            Glow(mx,my,25,0x85aaff,0.16);
            Glow(mx,my,15,0xffe5c7,0.16);
            for (int y = -10; y <= 10; y++)
            for (int x = -10; x <= 10; x++)
            {
                if (x*x+y*y > 97 || (x-4)*(x-4)+(y+4)*(y+4) < 96) continue;
                Dot(mx+x,my+y,x*x+y*y > 85 ? 0xffcfae : 0xfff2cf);
            }

            Wisp(14, 121, 76, 8, 17);
            Wisp(611, 106, 97, 10, 58);
            Wisp(543, 135, 48, 3, 21);
            Wisp(66, 166, 131, 13, 23);
            Wisp(96, 184, 72, 5, 27);
            Wisp(567, 183, 144, 15, 46);
            Wisp(350, 206, 130, 5, 77);
            Wisp(84, 210, 116, 9, 107);
            Wisp(243, 225, 84, 4, 135);
            Wisp(483, 219, 111, 7, 81);
            Wisp(20, 188, 66, 14, 136);
            Wisp(637, 157, 121, 19, 165);
            Wisp(627, 164, 88, 8, 386);
            Wisp(474, 193, 69, 6, 101);
        }

        // Alternating chipped banks of shadow and fine sunlit edges.
        private void Wisp(int x, int y, int width, int height, int seed)
        {
            x += Round((time - 12) * (0.36 + (seed%7)*0.10));
            // Sample the sky before any passing stars or neighboring clouds.
            int top = cloudLight[y];
            int c = Mix(top,Tint(0x4a3474,0x1c2156), y/310.0);
            int rim = Mix(top,Tint(0xffbd88,0xe376ee), Math.Max(0.08,(y-95)/156.0));
            for (int j = 0; j < 54; j++)
            {
                int n = Random(seed*263+j);
                int dx = n % (width*2) - width;
                double p = (1 - Math.Abs(dx)/(double)width);
                int dy = Round((0.4 - (n/566%15)*0.1)*height*p - dx*0.04);
                int length = 3 + n/13%(width/4);
                int h = 1 + Round(height*p*(n%3)*0.12);
                int u = x+dx-length/2, v = y+dy;
                if (j%3 == 1) Rect(u+4, v+h, length, 1, rim);
                Rect(u, v, length, h, Mix(c,top,(n%6)*0.09));
            }
            for (int i = 0; i < 10; i++)
            {
                int n = Random(seed*10+i);
                Rect(x+n%(width*2)-width,y+height/2+n%9,2+n%16,1,Mix(top,rim,0.54));
            }
        }

        private void Beacon(int x, int y, double phase)
        {
            double a = 0.2 + 0.8*Math.Max(0,Math.Cos(time*3.2+phase));
            Glow(x,y,6,0xff2277,0.53*a);
            Dot(x,y,0xff717a,a);
            Dot(x,y+1,0xff557f,a*0.9);
        }

        private void Tower()
        {
            const int x = 85;
            int red = Tint(0xee7366,0xff6078), light = 0xffc98d, steel = Tint(0x6d4264,0x5a4073);
            int ink = Tint(0x533967,0x3c3364);
            Glow(x,193,64,0xff6248,0.1);
            Glow(x,181,38,0xff6c56,0.13);
            Rect(x,115,1,42,steel);
            for (int i = 0; i < 5; i++)
            {
                int r = i/2;
                Rect(x-r,i*7+119,2*r+1,5,red);
                Rect(x-r,i*7+124,2*r+1,2,light);
                Rect(x,i*7+120,1,3,light);
            }
            Beacon(x,114,1);
            for (int j = 0; j < 132; j++)
            {
                int y = 152+j;
                double growth = Math.Max(0,(j-30)/98.0);
                int r = 2 + Round(j/27.0 + 23*Math.Pow(growth,2.9));
                double zig = Math.Abs((j%16)/8.0-1);
                for (int side=-1; side<=1; side+=2)
                {
                    int a = x + side*r;
                    Dot(a+side,y,steel);
                    Dot(a,y,j%5 == 0 ? light : red);
                    Dot(a-side,y,j%3 == 0 ? red : light);
                    int brace = x + side*Round(zig*r);
                    Dot(brace,y,steel);
                    Dot(brace-side,y,j%5 == 1 ? light : red);
                    if (r>9)
                    {
                        Dot(a-side*4,y,ink);
                        Dot(a-side*3,y,red);
                    }
                }
                if (j%8 == 0)
                {
                    Rect(x-r,y,r*2+1,1,steel);
                    Rect(x-r+1,y,r*2-1,1,red);
                }
            }
            for (int n = 0; n < 2; n++)
            {
                int y = n == 0 ? 161 : 205, r = n == 0 ? 5 : 12;
                Rect(x-r+1,y-2,2*r-1,9,ink);
                Rect(x-r,y,2*r+1,6,steel);
                Rect(x-r,y,2*r+1,1,light);
                Rect(x-r,y+4,2*r+1,1,red);
                for (int i = x-r+1; i < x+r; i+=2) Rect(i,y+2,1,2,0xffedb4);
                Glow(x,y+2,16,0xffb760,0.28);
                Beacon(x-r+1,y-2,0.5);
                Beacon(x+r-1,y-2,0.5);
            }
        }

        private void Distant()
        {
            for (int layer = 0; layer < 2; layer++)
            {
                int color = layer == 0 ? Tint(0xd08396,0x864e9a) : Tint(0xa6688e,0x684294);
                for (int x = -3; x < W;)
                {
                    int n = Random(715*x + layer*59);
                    int w = 4+n%9 + 3*layer;
                    int y = 247 + layer*11 + n/110%23 - Round(0.043*Math.Abs(x-320));
                    if (n%5==0) y -= 8 + n%19;
                    int c = Mix(color, Tint(0x804c87,0x423482), n%12/28.0);
                    Rect(x,y,w,80,c);
                    Rect(x+2,y-2,w-4,4,c);
                    if (n%3 == 0) Rect(x+w-3,y-3-n%7,1,10,c);
                    for (int v=y+1; v<290; v+=3)
                    for (int u=x+1; u<x+w-1; u+=3)
                    {
                        int seed = Random(v*50+u);
                        if ((seed%7)<3) Rect(u,v,2,1,Mix(c,Tint(0xffc085,0xe688f4),0.43));
                    }
                    x += w-1;
                }
            }
        }

        private void Roof(int x, int y, int w, int baseColor, int rim, int seed)
        {
            Rect(x-1,y,w+2,2,baseColor);
            Rect(x,y,w,1,rim);
            Rect(x+3,y-4,w/3,4,baseColor);
            Rect(x+4,y-5,w/3-2,1,rim);
            int u = x+w-7;
            switch (seed%4)
            {
                case 0:
                    Rect(u,y-15,1,15,baseColor);
                    Rect(u-4,y-10,9,1,baseColor);
                    Rect(u-4,y-7,9,1,baseColor);
                    for (int k=-1;k<=1;k++) Rect(u+k*3,y-11,1,6,baseColor);
                    break;
                case 1:
                    Rect(u-3,y-5,7,4,baseColor);
                    Rect(u-2,y-6,5,1,rim);
                    Rect(u-2,y-1,1,1,baseColor); Rect(u+2,y-1,1,1,baseColor);
                    break;
                case 2:
                    Rect(u,y-8,1,8,baseColor);
                    Rect(u+3,y-6,1,6,baseColor);
                    Beacon(u,y-9,x);
                    break;
            }
        }

        private void Block(int x, int y, int w, int kind, int depth)
        {
            int seed = Random(x*193 + y);
            int shade = depth==0 ? Tint(0x7a4a83,0x413480) :
                depth==1 ? Tint(0x412f64,0x262052) : Tint(0x211d44,0x121633);
            int ink = Mix(shade,0x100f31,0.14 + seed%5*0.045);
            int face = Mix(ink, Tint(0xd37b9c,0x6861de), depth==0 ? 0.25 : 0.15);
            int edge = Mix(face,Tint(0xffada2,0x7673ef),0.36);
            int side = w/4;
            int glass = Tint(0x9774ba,0x548add);
            int lamp = seed%3 == 0 ? Tint(0xffad86,0xffb384) : seed%2 == 1 ? 0x82bfdf : 0xff93ae;
            Roof(x,y,w,ink,edge,seed);
            Rect(x,y+1,w,H-y,ink);
            Rect(x,y+1,w-side,H-y,face);
            Rect(x,y+1,1,H-y,edge);
            Rect(x+w-side-1,y+1,1,H-y,ink);
            int step = kind==0 ? 4 : kind==1 ? 6 : 8;
            for (int v=y+3;v<H;v+=step)
            {
                int n = Random(v*723+x);
                if (kind == 0) Rect(x+1,v,w-side-2,2,ink);
                if (kind == 2)
                {
                    Rect(x-1,v+4,w-side+1,2,ink);
                    Rect(x-1,v+4,w-side+1,1,edge);
                }
                for (int a=x+2;a<x+w-side-3;a+=step-1)
                {
                    int h = Random(a*58+v);
                    bool lit = h%10 < (kind==0 ? 2 : 3) && n%7!=0;
                    int light = Mix(face,h%7 == 0 ? 0xffda83 : lamp,0.35+(h/15%6)*0.115);
                    int c = lit ? light : (h%4==0 ? Mix(ink,glass,0.28) : ink);
                    int j = kind == 0 ? 1 : kind == 1 ? 2 : 3;
                    Rect(a,v,step-2,j,c);
                    if (lit && kind==2) Rect(a+2,v,1,j,ink);
                }
                if (n%5!=0) Rect(x+w-side+1,v,side-3,1,n%4==1 ? Mix(ink,glass,0.55) : face);
            }
            if (kind == 0)
            {
                Rect(x+w-side+1,y+2,1,13+seed%21,Mix(ink,lamp,0.75));
                Beacon(x+1,y-1,seed);
            }
        }

        private void City()
        {
            Distant();
            Tower();
            for (int x = -8; x < W;)
            {
                int n = Random(x*903);
                int w = 15+n%19;
                int y = 261 + n/76%29 - Round(0.061*Math.Abs(x-320));
                if (x > 33 && x < 95) y += 17;
                Block(x,y,w,n%3,0);
                x += w-1;
            }
            Block(579,190,27,0,0);
            Rect(585,183,15,8,0x503e77);
            Rect(585,183,15,1,0xf47f95);
            Rect(589,177,7,6,0x48376a);
            Rect(593,165,1,12,0x403966);
            Rect(594,172,1,11,0xf698a9);
            Beacon(593,164,0.6);
            for (int i=0; i<5; i++) Rect(582+4*i,188,1,26,Tint(0xef8e97,0x665fea));
            Block(595,201,26,1,0);
            Block(570,218,27,0,0);
            Block(13,209,30,1,0);
            Block(132,228,22,0,0);
            Block(471,222,26,1,0);
            Block(488,241,27,0,0);
            for (int x = -4; x < W;)
            {
                int n = Random(x*33);
                int w = 23+n%24;
                int y = 282 + n/34%35 - Round(0.089*Math.Abs(x-320));
                Block(x,y,w,n/13%3,1);
                x += w-1;
            }
            Train();

            for (int x = -11; x < W;)
            {
                int n = Random(x*103);
                int w = 41+n%42;
                int y = 332 + n/43%37 - Round(0.139*Math.Abs(x-320));
                Block(x,y,w,2,2);
                x += w-1;
            }
            Wires();
        }

        private void Train()
        {
            int lead = Round((time*31+195)%1120)-155;
            for (int x = 0; x < W; x++)
            {
                int y = 311 - (x-320)/29;
                Rect(x,y,1,12,0x211b49);
                Dot(x,y,0xb37298);
                Dot(x,y+3,0x514287);
                if (x%53<7) Rect(x,y,1,42,0x1c183c);
                int offset = lead - x;
                if (offset < 0 || offset >= 255 || offset%51==50) continue;
                Rect(x,y-10,1,10,0x403568);
                Dot(x,y-10,0x9a77b4);
                Dot(x,y-3,Tint(0xf6878b,0xf26cb2));
                if (offset%51>2 && offset%51<48 && offset%51%6<4)
                    Rect(x,y-8,1,4,offset%51%9<5 ? 0xffcd8b : 0xe6a975);
            }
            Glow(lead,307-(lead-320)/29,10,0xffdfa1,0.82);
            Glow(lead-254,306-(lead-574)/29,7,0xff6381,0.64);
        }

        private void Wires()
        {
            int shade = 0x10132f;
            Rect(54,264,5,96,shade);
            Rect(40,273,34,3,shade);
            Rect(46,283,19,3,shade);
            Rect(56,259,1,10,shade);
            for (int x = 43; x<=71; x+=7) Rect(x,270,3,4,shade);
            for (int k=0; k<3; k++)
            for (int x=0; x<W; x++)
            {
                double u = (x-56-k*7)/300.0;
                int y = Round(271 + 5*k + u*57 + (u>0 ? u*(1-u)*(67 + k*6) : -112*u));
                Dot(x,y,shade);
            }
        }

        public Bitmap Draw(double seconds, double night)
        {
            time = seconds;
            dark = Math.Max(0,Math.Min(1,night));
            Sky();
            City();
            var b = frame.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,frame.PixelFormat);
            try { Marshal.Copy(pixels,0,b.Scan0,pixels.Length); }
            finally { frame.UnlockBits(b); }
            return frame;
        }
    }
}
