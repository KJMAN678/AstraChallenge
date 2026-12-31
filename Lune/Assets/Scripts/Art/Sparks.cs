using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed class Sparks : Model
    {
        const int Limit=14;
        readonly Piece[,] pool=new Piece[5,Limit];
        readonly int[] cursor=new int[5];
        public Sparks()
        {
            for(int k=0;k<5;k++)
            {
                Geo g=new Geo("Flash "+k);
                int c=k==0?0xff9756:k==1?0xff681d:k==2?0x67d9ff:k==3?0x77ffad:0xffeab8;
                if(k==0)
                {
                    for(int j=0;j<9;j++)
                    {
                        var a=Rad(j*2.41f)+Y(Sin(3.19f*j)*.73f);
                        g.Pole(a*.127f,a*(.451f+.18f*Sin(j*3.6f)),.027f,0,j%3==0?0xfff3bd:c,4);
                    }
                }
                else if(k==4)
                {
                    for(int i=0;i<13;i++)
                    {
                        V F(int v,float d)
                        {
                            float a=(v-6.5f)*.167f;
                            return P(Sin(a)*d,.126f*Sin(a*3),Cos(a)*d);
                        }
                        g.Face(F(i,1),F(i+1,1),F(i+1,.94f),F(i,.94f),c);
                    }
                }
                else
                {
                    g.Ball(default,.158f,.153f,.191f,c,8,4);
                    g.Ball(Z(.1f),.117f,.124f,.167f,0xfff3c9,7,3);
                    for(int i=0;i<11;i++)
                    {
                        V offset=P(.176f*Cos(i*2.4f),.176f*Sin(i*2.4f),-.08f*i);
                        g.Pole(offset,offset-Z(.127f),.063f-.004f*i,0,c,4);
                    }
                }
                for(int i=0;i<Limit;i++)pool[k,i]=Add(g,Surface.Glow);
            }
        }
        void Flash(int kind,V at,Q rot,float size)
        {
            int n=cursor[kind];if(n>=Limit || size<.006f)return;
            var m=pool[kind,n];cursor[kind]++;m.visible=true;m.position=at;m.rotation=rot;m.scale=size;
        }
        public void Tick(World world,Lens lens,float f)
        {
            for(int i=0;i<5;i++)cursor[i]=0;
            float now=world.Now+f;
            foreach(var a in world.Data.people)
            {
                if(a.battle<0 && now-a.hitAt>9)continue;
                V center=P(a.pos,Town.Height(a.pos)+.97f);
                var screen=lens.Project(center);
                if(screen.X<-.13f||screen.X>1.13f||screen.Y<-.31f||screen.Y>1.31f)continue;
                float hit=(now-a.hitAt)/9f;
                if(hit>=0 && hit<1)Flash(0,center,Rotation(a.heading+47*hit,21),Sin((.09f+.91f*hit)*Tau*.5f));
                if(a.battle<0||a.enemy<0||a.resolveAt<=a.windup)continue;
                var b=world.PersonAt(a.enemy);if(b==null)continue;
                var target=P(b.pos,Town.Height(b.pos)+.955f);
                float phase=(now-a.windup)/(a.resolveAt-a.windup);
                if(a.technique==AttackKind.Cut || a.technique==AttackKind.Crush || a.technique==AttackKind.Claw)
                {
                    if(phase>.71f && phase<1.21f)
                        Flash(4,center+Y(.14f),Rotation(a.heading+96*(phase-1),-9,29),.62f+.52f*Sin((phase-.71f)*Tau));
                }
                else if(phase>=0 && phase<1 && a.castingAt>=0)
                {
                    int type=a.technique==AttackKind.Heal?3:a.technique==AttackKind.Frost?2:1;
                    V pos=V.Lerp(center+Y(.55f),target,phase)+Y(.36f*Sin(phase*Tau*.5f));
                    Flash(type,pos,Rotation(a.heading,12,phase*270),.64f+.59f*Sin(phase*Tau*.5f));
                }
            }
            for(int i=0;i<5;i++)for(int j=cursor[i];j<Limit;j++)pool[i,j].visible=false;
        }
    }
}
