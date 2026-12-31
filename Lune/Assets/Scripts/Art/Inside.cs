using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public static class Indoors
    {
        public static Spot At(Person p)
        {
            if(p.inside<0 || p.inside>=Town.Houses.Length)return p.Ground;
            var h=Town.Houses[p.inside];
            float bed=h.x-h.width*.5f+.7f;
            if(p.Infant && !p.manual && p.act==Intent.Care)
                return new Spot(h.x-.58f,h.z-.49f);
            if(p.act==Intent.Sleep)return new Spot(bed,h.z+.03f);
            if(p.act==Intent.Toilet || p.act==Intent.Bath)return new Spot(h.x+h.width*.23f,h.z+.33f);
            return new Spot(h.x+.46f,h.z+.06f);
        }
        public static bool Carried(World world,Person p,out Person adult)
        {
            adult=null;
            if(!p.Infant || p.age>=3 || p.manual || p.inside>=0 || p.nursery || p.guardian<0 || !p.Alive)return false;
            adult=world.PersonAt(p.guardian);
            return adult!=null && adult.CanFight && adult.Adult && !adult.IsCreature && adult.party<0 &&
                adult.battle<0 && adult.inside<0 && adult.pos.Distance(p.pos)<.85f &&
                adult.act!=Intent.Sleep && adult.act!=Intent.Camp;
        }
        public static V CarrierPoint(Person adult,Person infant)
        {
            var pack=P((infant.id%2==0?1:-1)*.115f,.745f,-.225f)*Walker.Stature(adult);
            return Root(adult)+V.Transform(pack,Rotation(adult.Facing));
        }
        public static V Root(Person p)=>P(At(p),p.inside<0?Town.Height(p.Ground)+.02f:.104f);
    }

    public sealed partial class Village
    {
        readonly System.Collections.Generic.List<Piece> rooms=new System.Collections.Generic.List<Piece>();
        void Room(House h)
        {
            Piece part=Add(h.name+"・室内",Surface.Room);
            part.visible=false;rooms.Add(part);
            var g=part.mesh;
            V p=P(h.x,0,h.z);
            float w=h.width,d=h.depth,back=d*.5f-.08f,side=w*.5f-.08f;
            for(int j=0;j<13;j++)
                g.Box(p+Z(d*((j+.5f)/13-.5f)),w,.165f,d/13-.008f,r.Tone(0x996640,.13f));
            g.Box(p+P(0,1.19f,back),w,2.3f,.16f,Plaster);
            g.Box(p+P(side,1.18f,0),.16f,2.25f,d,0xceae7f);
            g.Box(p+P(-side,.231f,0),.156f,.35f,d,Stone);
            foreach(int s in new[]{1,-1})
            {
                g.Box(p+P(s*side,1.153f,back),.213f,2.44f,.192f,Cedar);
                g.Box(p+P(0,1.23f+s*1.07f,back-.078f),w,.126f,.12f,Oak);
                g.Box(p+P(side-.089f,1.23f+s*1.07f,0),.12f,.126f,d,Oak);
            }
            if(h.name!="公衆トイレ")
            {
                Window(g,p+P(-w*.23f,1.48f,back-.12f),3,false);
                g.Box(p+P(.14f,.093f,-.26f),w*.54f,.022f,d*.61f,0x8d3730);
                g.Box(p+P(.14f,.107f,-.26f),w*.51f,.01f,d*.58f,0xc18b48);
                g.Box(p+P(.14f,.115f,-.26f),w*.48f,.013f,d*.54f,0x8e3d37);
                var bed=p+P(-w*.5f+.7f,0,.03f);
                g.Box(bed+Y(.3f),1.02f,.36f,2.05f,Oak);
                g.Box(bed+Y(.486f),.98f,.137f,2,0xcdb691);
                g.Box(bed+P(0,.601f,.757f),.667f,.16f,.39f,0xf4e7c5);
                g.Box(bed+P(0,.54f,-.284f),1,.098f,1.43f,0x366565);
                g.Box(bed+P(0,.59f,.34f),1.016f,.071f,.167f,0x87b5a2);
                g.Box(bed+P(0,.41f,1.055f),1.12f,.804f,.106f,Oak);
                for(int z=-1;z<=1;z+=2)for(int x=-1;x<=1;x+=2)
                    g.Box(bed+P(.493f*x,.419f,.996f*z),.102f,.696f,.116f,Cedar);
                V chair=p+P(.46f,0,.06f);
                g.Box(chair+Y(.537f),.58f,.104f,.56f,Planks);
                g.Box(chair+P(0,.92f,.269f),.58f,.41f,.086f,Cedar);
                V table=chair+Z(-.661f);
                g.Box(table+Y(.831f),1.12f,.117f,.68f,r.Tone(Planks));
                for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2)
                {
                    g.Box(chair+P(j*.222f,.34f,i*.207f),.068f,.513f,.074f,Oak);
                    g.Box(table+P(j*.462f,.46f,i*.237f),.079f,.758f,.079f,Oak);
                }
                g.Pole(table+Y(.895f),table+Y(.932f),.142f,.181f,0xffebc2,12);
                g.Ball(table+Y(.945f),.106f,.063f,.082f,0xba6f36);
                g.Pole(table+P(-.373f,.88f,.06f),table+P(-.373f,1.038f,.06f),.073f,.064f,0xe6c38f);
                var shelf=p+P(.12f,1.592f,back-.18f);
                g.Box(shelf,1.14f,.068f,.31f,Cedar);
                for(int i=0;i<4;i++)g.Box(shelf+P(-.441f+.127f*i,.18f,0),.107f,r.Range(.22f,.347f),.21f,
                    (new[]{Clay,JadeWood,Plaster,Slate})[i],0,0,r.Range(-4,5));
            }
            var screen=p+P(w*.233f,0,.364f);
            if(h.name=="公衆トイレ" || h.name=="共同浴場")for(int j=0;j<3;j++)
            {
                var slat=screen+P((j-1)*.39f,1.005f,-.387f+Math.Abs(j-1)*.073f);
                g.Box(slat,.412f,1.71f,.054f,Oak,j==0?19:j==1?0:-19);
                g.Box(slat,.349f,1.48f,.059f,0xd8c597,j==0?19:j==1?0:-19);
                g.Box(slat+Y(.26f),.35f,.077f,.065f,0x58988a,j==0?19:j==1?0:-19);
            }
            Lantern(g,p+P(.71f,1.319f,back-.231f),1.13f);
        }
        const int JadeWood=0x23685e;
    }
}
