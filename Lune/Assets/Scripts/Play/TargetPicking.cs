using System;
using Lune.Art;

namespace Lune.Play
{
    public sealed partial class Game
    {
        // Intersect the pointer ray with the volume players see. A roof,
        // counter and training post can project several metres past their feet.
        bool PickObject(float x,float y,out Target result)
        {
            var origin=Camera.OnPlane(x/W,y/H);
            var slope=Camera.OnPlane(x/W,y/H,1)-origin;
            float best=-1;
            Target closest=default;
            static bool Clip(float start,float step,float half,ref float low,ref float high)
            {
                if(Math.Abs(step)<.00001f)return Math.Abs(start)<=half;
                float a=(-half-start)/step,b=(half-start)/step;
                low=Math.Max(low,Math.Min(a,b));high=Math.Min(high,Math.Max(a,b));
                return low<=high;
            }
            void Box(Target candidate,Spot centre,float width,float depth,float high,float low=0)
            {
                if(high<=best || !Clip(origin.X-centre.x,slope.X,width*.5f,ref low,ref high) ||
                   !Clip(origin.Z-centre.z,slope.Z,depth*.5f,ref low,ref high) || high<=best)return;
                closest=candidate;best=high;
            }

            for(int i=0;i<World.BuildingCount;i++)
            {
                if(World.Destroyed(i) || World.IsRealm && i==(int)Place.Castle)continue;
                var h=Town.Houses[i];
                var centre=new Spot(h.x,h.z);
                if(Math.Abs(origin.X-h.x)>10 || Math.Abs(origin.Z-h.z)>15)continue;
                var house=SiteTarget(i);
                Box(house,centre,h.width,h.depth,RoofsVisible?h.wall:.66f);
                if(RoofsVisible)
                {
                    Box(house,centre,h.width+.25f,h.depth+.25f,h.wall+.36f,h.wall);
                    Box(house,centre,h.width*.66f,h.depth,h.wall+1.36f,h.wall+.34f);
                }
                var shop=World.Shop(i);
                if(shop!=null && i!=(int)Place.Weapon && !shop.closed)
                    Box(house,Lune.World.AtShop(i)+new Spot(0,-.5f),1.91f,.89f,1.10f);
            }
            if(World.Available((int)Place.Weapon))
            {
                var counter=SiteTarget((int)Place.Weapon,"広場の武具店");
                Box(counter,Town.Counter,2.74f,.85f,1.12f);
                Box(counter,Town.Counter+new Spot(0,.67f),3.05f,1.64f,3.12f,2.58f);
            }
            if(World.Available((int)Place.Forge))
            {
                var bar=Village.HotBar;
                Box(SiteTarget((int)Place.Forge,"鍛冶場の金床"),new Spot(bar.X,bar.Z),1.14f,.82f,1.07f);
            }
            Box(new Target(TargetKind.Square,"広場の噴水",Town.Concert),Town.Fountain,2.11f,2.08f,.78f);
            Box(new Target(TargetKind.Square,"広場の噴水",Town.Concert),Town.Fountain,.73f,.73f,2.3f);
            for(int i=0;i<Town.Posts;i++)
                Box(new Target(TargetKind.Practice,"稽古場の訓練人形",Town.Mark(i),i),Town.StrawPost(i),1.02f,.7f,1.89f);

            void Court(CastlePlan c)
            {
                if(!c.dark && World.Destroyed((int)Place.Castle))return;
                if(RoofsVisible)
                {
                    var building=new Target(TargetKind.Waypoint,c.dark?"黒曜城の門":"リュネ城の門",c.gate);
                    var r=c.bounds;
                    Box(building,new Spot((r.x0+r.x1)*.5f,r.z1-2.92f),r.x1-r.x0,5.88f,6.3f);
                    Box(building,c.gate,2.8f,1.05f,3.8f);
                }
                else
                {
                    Box(new Target(TargetKind.Throne,c.dark?"魔王の玉座":"国王の玉座",c.throne+new Spot(0,-1.2f),-1,c),
                        c.throne+new Spot(0,.31f),1.72f,1.27f,3.23f);
                    Box(new Target(TargetKind.Table,"軍議卓",c.Guest,-1,c),c.table,2.82f,2.01f,1.17f);
                }
                if(!RoofsVisible || !c.RoofOver(c.TargetFace))
                    Box(new Target(TargetKind.Practice,c.dark?"黒曜城の的":"王城の的",c.training,-1,c),
                        c.TargetFace,1.22f,.86f,2.12f);
            }
            if(World.IsRealm){Court(CastlePlan.Royal);Court(CastlePlan.Black);}
            result=closest;return best>=0;
        }

        void ChooseLocation(int which)
        {
            if(page!=Page.Map || World.Data.controlled<0 || which==CapitalOverview ||
               !World.IsRealm && (which==3 || which>=14 && which!=TreasureRoom))
            {Visit(which);return;}
            int place=which==CapitalPalace?1:which;
            string title=place switch{16=>"王城の軍議卓",17=>"竜の巣",18=>"魔王の軍議卓",_=>LocationName(place)};
            var target=place switch
            {
                0=>new Target(TargetKind.Square,title,Town.Concert),
                1 when World.IsRealm=>new Target(TargetKind.Waypoint,title,CastlePlan.Royal.gate),
                3=>new Target(TargetKind.Waypoint,title,CastlePlan.Black.gate),
                4=>SiteTarget((int)Place.Weapon,title),
                5=>SiteTarget((int)Place.Inn,title),
                6=>SiteTarget((int)Place.Church,title),
                7=>SiteTarget((int)Place.Guild,title),
                8=>SiteTarget((int)Place.Forge,title),
                9=>SiteTarget((int)Place.Bath,title),
                10=>SiteTarget((int)Place.Nursery,title),
                11=>new Target(TargetKind.Practice,title,Town.Training),
                16=>new Target(TargetKind.Table,title,CastlePlan.Royal.Guest,-1,CastlePlan.Royal),
                17=>new Target(TargetKind.Waypoint,title,CastlePlan.Nest+new Spot(0,-1.45f)),
                18=>new Target(TargetKind.Table,title,CastlePlan.Black.Guest,-1,CastlePlan.Black),
                TreasureRoom=>new Target(TargetKind.Waypoint,title,MoonHalls.Chest),
                _=>new Target(TargetKind.Waypoint,title,locations[place].where)
            };
            Offer(target,which);
        }

        void MapClick()
        {
            if(World.Data.controlled<0 || page!=Page.Map)return;
            float u=(mx-(pageX+24))/(pageW-48),v=(my-(pageY+103))/(pageH-194);
            var at=new Spot(91*u-32,World.IsRealm?33-60*v:19-46*v);
            int who=-1;float best=5*5;
            foreach(var person in World.Data.people)
            {
                if(!person.Alive)continue;
                float dx=(person.Ground.x-at.x)*(pageW-48)/91;
                float dy=(person.Ground.z-at.z)*(pageH-194)/(World.IsRealm?60:46);
                float d=dx*dx+dy*dy;
                if(d>=best)continue;
                who=person.id;best=d;
            }
            if(who>=0){SelectAt(mx,my,who);return;}
            for(int i=0;i<World.BuildingCount;i++)
                if(!World.Destroyed(i) && Town.Houses[i].Bounds.Contains(at))
                {
                    if(i==(int)Place.Castle && World.IsRealm)ChooseLocation(1);
                    else Offer(SiteTarget(i));
                    return;
                }
            SendTo(at);
        }
    }
}
