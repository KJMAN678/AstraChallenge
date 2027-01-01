using System;
using System.Collections.Generic;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static readonly (string name,Spot where)[] locations={
            ("鐘の広場",new Spot(-.35f,.42f)),("王城",Town.At(Place.Castle)),("地下回廊",Town.Vault),
            ("魔王城",Town.Citadel),("武具店",Town.Customer),("白鹿亭",Town.Inn),("教会",Town.At(Place.Church)),
            ("ギルド",Town.At(Place.Guild)),("鍛冶場",Town.At(Place.Forge)),("浴場",Town.At(Place.Bath)),
            ("託児所",Town.At(Place.Nursery)),("稽古場",Town.Training),("石橋",new Spot(8,1.45f)),
            ("鹿鳴きの森",Town.Meadow),("飼育場",Town.Pens),("魔族の家",Town.Den)
        };
        static Spot YardFocus=>Town.Training+new Spot(-.41f,-.84f);
        const int CapitalPalace=19,CapitalOverview=20,TreasureRoom=21;
        void ViewDungeon(float aspect)
        {
            Camera.focus=P(32.88f,1.02f,-6.86f);
            Camera.height=Math.Min(Camera.Limit,Math.Max(23.1f,29.5f/Math.Max(.12f,aspect)));
        }
        void ViewTreasure()
        {
            Camera.focus=P(MoonHalls.Chest,.84f);
            Camera.height=7.58f;
        }
        void ViewYard()
        {
            Camera.focus=P(YardFocus,1.07f);
            Camera.height=7.34f;
        }
        void Visit(int which)
        {
            if(which<0 || which>TreasureRoom)return;
            if(!World.IsRealm && (which==3 || which>=14 && which!=TreasureRoom))VisitRegion(0,false);
            if(which==CapitalPalace)which=1;
            follow=-1;Close();Select(-1);
            if(which==CapitalOverview){Camera.ShowMap();return;}
            if(which==2){ViewDungeon(Camera.width/Camera.height);return;}
            if(which==TreasureRoom){ViewTreasure();return;}
            if(which==11){ViewYard();return;}
            if(World.IsRealm && (which==1 || which==3 || which>=16)){ViewCourt(which);return;}
            if(which>=16)return;
            MoveCamera(P(locations[which].where,which==1||which==3?5.83f:.78f));
            Camera.height=which==1||which==3?20:which==8?6.14f:8.54f;
        }
        string LocationName(int id)
        {
            if(id==CapitalPalace)return World.IsRealm?"王城":"王都の王城";
            if(id==TreasureRoom)return "宝物庫";
            if(World.IsRealm)return locations[id].name;
            return id switch{0=>World.SquareName,1=>"領主の館",3=>"王都の魔王城",14=>"王都の飼育場",_=>locations[id].name};
        }
        void Atlas()
        {
            Sheet(World.Towns.Count>1?World.RegionName+" 周辺図":"リュネ周辺図",World.Data.controlled>=0?
                "憑依中　地面で移動、地名や人の点で指示。地名の「現地を見る」でカメラだけ移動。":
                "地名を選ぶと、その場所へカメラが移ります。　金色の点はお気に入りです。",849,581,Mark.Diamond);
            float x=pageX+24,y=pageY+103,w=pageW-48,h=pageH-194;
            Rect(x,y,w,h,0x2b5049,10);
            Area(x,y,w,h,Button.MapGround);
            float U(float a)=>x+(a+32)/91*w;
            float V(float a)=>World.IsRealm?y+(33-a)/60*h:y+(19-a)/46*h;
            void Path(float x0,float z0,float x1,float z1,int color,float size)
                =>Line(U(x0),V(z0),U(x1),V(z1),color,size,.86f);
            void Road(float a,float b,float c,float d)=>Path(a,b,c,d,0xb39865,4.3f);
            for(int k=0;k<55;k++)
            {
                float f=k*1.87f;
                float u=k%2==0?17+4*Sin(f):24+3*Cos(f);
                float v=k%2==0?8+5*Cos(f):6+6*Sin(f);
                Dot(U(u),V((k%3==1?-1:1)*v),5+2*Cos(f),0x33664d,.81f);
            }
            Rect(U(8)-w*.0275f,y,w*.055f,h,0x326d7a);
            Path(7.1f,-26.1f,7.1f,World.IsRealm?32:18.2f,0x79b4b4,1.2f);
            Path(9.6f,-26.1f,9.6f,World.IsRealm?32:18.2f,0x79b4b4,1.2f);
            Road(-22,11,-20,-7);Road(-20,-2,-1,-2);Road(-17,-8,.1f,-8);
            Road(-10,-17,-10,11);Road(-15,-15,3,-15);Road(-14,4,3,4);Road(0,-17,0,12);
            Road(-20,-25,-20,-5);Road(-20,-24,3,-24);Road(-1,1.45f,41,1.45f);Road(41,1.45f,49,4);Road(49,-4,49,6);
            for(int i=0;i<World.BuildingCount;i++)
            {
                var building=Town.Houses[i];
                float bw=Math.Max(9,building.width*w/112),bh=Math.Max(9,building.depth*h/54);
                float left=U(building.x)-bw/2,top=V(building.z)-bh/2;
                Rect(left,top,bw,bh,0x173336,3);
                if(World.Destroyed(i))
                {
                    Line(left+2,top+2,left+bw-2,top+bh-2,0xf2946a,2);
                    Line(left+2,top+bh-2,left+bw-2,top+2,0xf2946a,2);
                    continue;
                }
                Rect(left+1,top,bw-2,bh-2,building.style==4?0x67898e:0xb67650,3);
                Line(left+bw*.5f,top+2,left+bw*.5f,top+bh-4,0xedd0a3,1.2f);
            }
            void Room(float a,float b,float c,float d,int tint)
                =>Rect(U(a),V(d),U(b)-U(a),V(c)-V(d),tint,2);
            Room(28,40,MoonHalls.North,6.4f,0x655d72);
            Room(MoonHalls.West,MoonHalls.East,MoonHalls.South,MoonHalls.North,0x4b435a);
            Room(MoonHalls.West,MoonHalls.Divide,MoonHalls.Near,MoonHalls.North,0x326775);
            Room(MoonHalls.Divide,MoonHalls.East,MoonHalls.Near,MoonHalls.North,0x815c49);
            Room(MoonHalls.West,MoonHalls.East,MoonHalls.Far,MoonHalls.Near,0x27849b);
            foreach(var wall in MoonHalls.Walls)Room(wall.x0,wall.x1,wall.z0,wall.z1,0x968b92);
            foreach(float span in new[]{MoonHalls.Stone,MoonHalls.Wood})
                Room(span-MoonHalls.HalfBridge,span+MoonHalls.HalfBridge,MoonHalls.Far-.5f,MoonHalls.Near+.5f,
                    span==MoonHalls.Stone?0xacacb6:0xca965f);
            Path(28.1f,1.45f,40,1.45f,0xdec79c,2.1f);
            Path(30.1f,1.45f,MoonHalls.Stone,-8.98f,0x95dbe5,1.65f);
            Path(37.74f,1.45f,MoonHalls.Wood,-8.98f,0xf4cf90,1.65f);
            DrawTopic(Topic.Treasure,U(MoonHalls.Chest.x),V(MoonHalls.Chest.z),.42f,1);
            Rect(U(44f),V(11),w*.124f,h*.145f,0x33232c,4);
            for(int j=0;j<4;j++)Dot(U(44+(j/2)*10.9f),V(11-(j%2)*6.28f),6,0x96505a);
            if(World.IsRealm)
            {
                foreach(var plan in new[]{CastlePlan.Royal,CastlePlan.Black})
                {
                    if(!plan.dark && World.Destroyed((int)Place.Castle))continue;
                    var r=plan.bounds;
                    Rect(U(r.x0),V(r.z1),U(r.x1)-U(r.x0),V(r.z0)-V(r.z1),plan.dark?0x853f45:0x648597,7);
                    Rect(U(r.x0+2),V(r.z1-3),U(r.x1-2)-U(r.x0+2),V(r.z0+2)-V(r.z1-3),plan.dark?0x4c333e:0x315b65,4);
                }
            }
            foreach(var p in World.Data.people)
            {
                if(!p.Alive||p.Ground.x<-30||p.Ground.x>57||p.Ground.z<-22||p.Ground.z>(World.IsRealm?31:19))continue;
                float a=U(p.Ground.x),b=V(p.Ground.z);
                Dot(a,b,p.favorite?4:2.35f,p.favorite?Gold:p.army?0xf28771:Paper);
            }
            float centreX=U(Camera.focus.X),centreY=V(Camera.focus.Z);
            if(centreX>x && centreX<x+w &&centreY>y && centreY<y+h)
                Icon(Mark.Diamond,centreX,centreY,Gold,12);
            void PlaceName(int id,float a,float b)
            {
                var label=LocationName(id);
                float width=label.Length*13+22;
                float left=Clamp(U(a)-width/2,x+4,x+w-width-4),top=V(b)-13;
                bool over=Area(left,top,width,27,Button.Visit,id);
                Rect(left,top,width,27,over?Gold:Night,5,.92f);
                Text(label,left,top,width,27,13,over?Ink:Paper,1,1);
            }
            PlaceName(1,-22,World.IsRealm?23:15);PlaceName(6,-15,7);PlaceName(7,-17.1f,.3f);
            PlaceName(0,-1,-3.16f);PlaceName(10,-9,-19);PlaceName(12,8,6);
            PlaceName(8,-16,-9);PlaceName(9,-6,-12);PlaceName(13,21,-2.6f);
            PlaceName(2,34,6.2f);PlaceName(3,49,World.IsRealm?25:12.62f);PlaceName(14,46,-6.75f);
            PlaceName(TreasureRoom,32.7f,-20.45f);
            if(World.Towns.Count>1)Tag("広域図   B",x+w-145,pageY+14,98,35,Button.Provinces,0,true,13);
            Tag(World.IsRealm?"全景を見る":"王都の全景",x+w*.5f-53,y+6,106,30,Button.Visit,CapitalOverview,true,13);
            if(World.IsRealm)
            {
                Tag("王家   R",x+w-174,y+h-42,79,35,Button.Royal,0,false,13);
                Tag("魔王軍   K",x+w-89,y+h-42,82,35,Button.Court,0,false,13);
                Tag("王城の軍議卓",x+5,y+6,106,30,Button.Visit,16,false,13);
                Tag("竜の巣",x+w-184,y+6,66,30,Button.Visit,17,false,13);
                Tag("魔王の軍議卓",x+w-112,y+6,106,30,Button.Visit,18,false,13);
            }
            // Keep the local manor separate. Both shortcuts below lead to the
            // one real capital on the same simulation clock.
            float bx=x,by=pageY+pageH-69;
            foreach(int id in new[]{4,5,11,6,13,2,CapitalPalace,3})
            {
                Tag(LocationName(id),bx,by,w/8-5,41,Button.Visit,id,false,13);
                bx+=w/8;
            }
        }
    }
}
