using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public static class Indoors
    {
        public static bool Carried(World world,Person p,out Person adult)
        {
            adult=null;
            if(!p.Infant || p.age>=3 || p.manual || p.inside>=0 || p.nursery || p.guardian<0 || !p.Alive)return false;
            adult=world.PersonAt(p.guardian);
            return adult!=null && adult.CanFight && adult.Adult && !adult.IsCreature && adult.party<0 &&
                adult.battle<0 && adult.inside<0 && adult.pos.Distance(p.pos)<.85f &&
                adult.act!=Intent.Sleep && adult.act!=Intent.Camp;
        }
        internal static bool InArms(Person adult,Person infant)=>infant!=null &&
            infant.legend==LegendOrigin.Birth && infant.age==0 && infant.mother==adult.id &&
            infant.guardian==adult.id && adult.act==Intent.Care && adult.begun==infant.born &&
            !adult.manual && !adult.Walking;
        internal static V Sling(Person adult,Person infant)
            =>P((infant.id%2==0?1:-1)*.115f,.745f,-.225f)*Walker.Stature(adult);
        public static V CarrierPoint(Person adult,Person infant)
            =>Root(adult)+V.Transform(Sling(adult,infant),Rotation(adult.Facing));
        public static V Root(Person p)=>P(p.Ground,Town.Height(p.Ground)+.02f);
    }

    public sealed partial class Village
    {
        readonly List<Piece> rooms=new List<Piece>();
        readonly List<Piece> cots=new List<Piece>(),tables=new List<Piece>();
        readonly Geo cotShape=new Geo("寝台"),tableShape=new Geo("食卓");
        const int JadeWood=0x23685e;
        static readonly int[] textiles={0x883c39,0x315867,0x916332,0x355950,0x764b60};

        void Room(House h)
        {
            int site=rooms.Count;
            var part=Add(h.name+"・室内",Surface.Room);
            part.visible=false;rooms.Add(part);
            var g=part.mesh;
            V p=P(h.x,0,h.z);
            float w=h.width,d=h.depth,back=d*.5f-.08f,side=w*.5f-.08f;
            int accent=textiles[(site+h.style)%textiles.Length];
            bool tiles=site==(int)Place.Bath || site==(int)Place.Toilet || site==(int)Place.Forge;
            // A low sill at the back preserves the outline without masking people on the next street.
            for(int j=0;j<13;j++)
                g.Box(p+Z(d*((j+.5f)/13-.5f)),w,.165f,d/13-.008f,r.Tone(tiles?0x8c8981:0x986c49,.115f));
            g.Box(p+P(0,.38f,back),w,.66f,.16f,tiles?Stone:Plaster);
            g.Box(p+P(0,.721f,back),w,.077f,.193f,Cedar);
            g.Box(p+P(0,.208f,back-.08f),w,.095f,.056f,Oak);
            g.Box(p+P(0,.063f,-d*.5f),w,.123f,.061f,Cedar);
            foreach(int s in new[]{-1,1})
            {
                g.Box(p+P(s*side,.206f,0),.152f,.31f,d,tiles?Stone:Plaster);
                g.Box(p+P(s*side,.383f,0),.171f,.056f,d,Oak);
                g.Box(p+P(s*side,.432f,back),.205f,.801f,.201f,Cedar);
                g.Box(p+P(s*side,.245f,-back),.178f,.424f,.18f,Cedar);
                g.Box(p+P(s*side,.814f,back),.214f,.057f,.212f,brass);
            }
            if(site!=(int)Place.Toilet)
            {
                if(!tiles)
                {
                    g.Box(p+P(.067f,.089f,-.10f),w*.73f,.012f,d*.71f,accent);
                    g.Box(p+P(.067f,.097f,-.10f),w*.73f-.109f,.009f,d*.71f-.11f,0xcf9f57);
                    g.Box(p+P(.067f,.103f,-.10f),w*.73f-.18f,.007f,d*.71f-.18f,Shade(accent,1.13f));
                }
                var shelf=p+P(w*.14f,.636f,back-.148f);
                g.Box(shelf,.941f,.068f,.261f,r.Tone(Planks));
                for(int i=0;i<4;i++)
                    g.Box(shelf+P(-.251f+.123f*i,.15f,0),.105f,r.Range(.181f,.264f),.177f,
                        i==0?Clay:i==1?JadeWood:i==2?Plaster:Slate,0,0,r.Range(-4,5));
                Lantern(g,p+P(side-.236f,.788f,back),.77f);
            }
            if(!Town.IsHome(site) && site!=(int)Place.Inn)FurnishRoom(g,(Place)site,p,w,d,accent);
        }

        // Share each mesh across the town. Reuse slots as residents arrive and leave.
        void ShowFurniture()
        {
            int usedCots=0,usedTables=0;
            void PlacePiece(List<Piece> pool,Geo shape,int index,Spot location,float scale)
            {
                if(index==pool.Count)pool.Add(Add(shape,Surface.Room));
                var item=pool[index];
                item.position=P(location,.104f*(1-scale));item.scale=scale;
                item.visible=true;
            }
            void Furnish(int site)
            {
                if(!rooms[site].visible)return;
                var plan=layout.plans[site];
                for(int i=0;i<plan.beds;i++)PlacePiece(cots,cotShape,usedCots++,plan.Bed(i),plan.scale);
                for(int i=0;i<plan.tables;i++)PlacePiece(tables,tableShape,usedTables++,plan.Table(i),plan.scale);
            }
            Furnish((int)Place.Inn);
            foreach(int site in Town.Homes)Furnish(site);
            for(int j=usedCots;j<cots.Count;j++)cots[j].visible=false;
            for(int j=usedTables;j<tables.Count;j++)tables[j].visible=false;
        }
        static void SmallBed(Geo g,float w,int color)
        {
            g.Box(Y(.285f),w,.332f,1.966f,Oak);
            g.Box(Y(.461f),w-.043f,.137f,1.94f,0xdbc49f);
            g.Box(P(0,.551f,.70f),w*.85f,.12f,.402f,0xffedc9);
            g.Box(P(0,.532f,-.28f),w-.019f,.054f,1.42f,color);
            g.Box(P(0,.568f,.336f),w-.022f,.033f,.131f,Mix(color,Plaster,.55f));
            g.Box(P(0,.406f,1.016f),w,.711f,.097f,Cedar);
            for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2)
                g.Box(P((w*.5f-.052f)*side,.355f,.947f*end),.096f,.596f,.101f,Planks);
        }
        static void DiningSet(Geo g)
        {
            g.Box(Y(.793f),.676f,.116f,.675f,Planks);
            g.Box(Y(.859f),.681f,.013f,.314f,0x963e33);
            for(int s=-1;s<=1;s+=2)
            {
                var bench=Z(.686f*s);
                g.Box(bench+Y(.512f),.623f,.115f,.434f,Oak);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=.226f*side;
                    g.Box(bench+P(x,.29f,0),.091f,.413f,.39f,Cedar);
                    g.Box(P(x,.424f,.233f*s),.081f,.63f,.084f,Cedar);
                }
            }
            g.Pole(Y(.874f),Y(.912f),.138f,.17f,0xffebc2,12);
            g.Ball(Y(.944f),.102f,.068f,.087f,0xce8e42);
            g.Pole(P(-.208f,.85f,.145f),P(-.208f,1.023f,.145f),.062f,.055f,0xc89663);
        }
        void FurnishRoom(Geo g,Place site,V p,float w,float d,int accent)
        {
            // Public buildings can be read from above even with their facades removed.
            var back=p+Z(d*.5f-.56f);
            switch(site)
            {
                case Place.Bath:
                    g.Box(p+Y(.123f),w-.71f,.078f,d-.716f,0x4f9797);
                    foreach(int s in new[]{-1,1})
                    {
                        g.Box(p+P(0,.18f,s*(d*.5f-.32f)),w-.39f,.188f,.153f,Stone);
                        g.Box(p+P(s*(w*.5f-.31f),.18f,0),.149f,.188f,d-.61f,Stone);
                    }
                    break;
                case Place.Toilet:
                    for(int i=-1;i<=1;i++)
                    {
                        var screen=p+P(.726f*i,0,-d*.5f+.16f);
                        g.Box(screen+Y(.41f),.703f,.673f,.079f,Oak);
                        g.Box(screen+Y(.418f),.595f,.529f,.092f,0xcfb277);
                        g.Box(screen+Y(.584f),.598f,.064f,.101f,JadeWood);
                    }
                    break;
                case Place.Church:
                    g.Box(back+Y(.39f),1.85f,.628f,.51f,Stone);
                    g.Box(back+Y(.719f),1.997f,.092f,.574f,Ivory);
                    g.Box(back+Y(.78f),.58f,.05f,.55f,accent);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Lantern(g,back+P(.71f*s,.796f,0),.67f);
                        for(int i=0;i<2;i++)g.Box(p+P(s*1.18f,.269f,-i*.809f),1.13f,.386f,.35f,Cedar);
                    }
                    break;
                case Place.Tower:
                    g.Pole(p+Y(.11f),p+Y(.292f),.811f,.72f,Stone,10);
                    g.Pole(p+Y(.297f),p+Y(.53f),.527f,.414f,brass,12);
                    g.Pole(p+Y(.525f),p+Y(.844f),.158f,.139f,Dark,8);
                    break;
                case Place.Nursery:
                    for(int j=0;j<6;j++)
                        g.Box(back+P(j*.22f-.62f,.217f,(j%2)*.13f),.221f,.235f,.205f,
                            textiles[j%textiles.Length],j*16);
                    break;
                case Place.Barracks:
                    for(int j=0;j<4;j++)
                    {
                        var cot=back+P(j*.946f-1.41f,0,-.766f);
                        g.Box(cot+Y(.278f),.762f,.34f,1.87f,Oak);
                        g.Box(cot+Y(.48f),.732f,.119f,1.832f,0x405d7a);
                        g.Box(cot+P(0,.593f,.579f),.574f,.118f,.395f,Ivory);
                    }
                    break;
                case Place.Guild:case Place.Castle:
                    g.Box(p+Y(.386f),1.82f,.571f,1.06f,Cedar);
                    g.Box(p+Y(.717f),2.016f,.126f,1.197f,Planks);
                    g.Box(p+Y(.795f),1.45f,.02f,.83f,Plaster,8);
                    for(int i=0;i<7;i++)g.Box(p+P(.148f*i-.47f,.823f,.155f*Sin(i)),.136f,.036f,.066f,0x376b75,i*21);
                    break;
                default:
                    for(int side=-1;side<=1;side+=2)
                    {
                        g.Box(back+P(.69f*side,.369f,0),.946f,.548f,.513f,Oak);
                        g.Box(back+P(.69f*side,.674f,0),1.04f,.086f,.564f,Planks);
                        for(int i=-1;i<=1;i++)
                            g.Ball(back+P(.69f*side+.235f*i,.815f,0),.105f,.123f,.14f,
                                site==Place.Bakery?0xc0843b:site==Place.Goods?accent:Metal,7,3);
                    }
                    break;
            }
        }
    }
}
