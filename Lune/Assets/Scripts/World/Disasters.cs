using System;
using System.Collections.Generic;

namespace Lune
{
    public sealed partial class World
    {
        void StartDisaster(int grade)
        {
            var s=Events;
            bool quake=Here==EventKind.Quake;
            int roll=s.Draw(100);
            s.grade=grade>0?grade:roll<60?1:roll<90?2:3;
            s.until=Now+Hz*(quake?44:95+25*s.grade);
            // Start on the populated side of the map. Outlying houses are
            // also at risk, especially along the river in a storm.
            var sites=new[]{3,2,4,0,5,7,9,14,16,19};
            int origin=sites[s.Draw(sites.Length)];
            if(!quake && s.Draw(2)==0)origin=(int)Place.Mill;
            s.centre=Town.Door(origin);
            var witness=NearestWitness(s.centre);
            s.anchor=witness.id;
            string intro=quake?"地面が鳴り、住人が広場へ逃げ出した。":"強風で荷運びが止まり、住人が避難を始めた。";
            Announce(Here,witness,Magnitudes[s.grade]+"の"+EventNames[(int)Here]+"。"+intro,s.centre);
            foreach(var p in active)
            {
                if(!FreeForEvent(p) || p.Infant || p.army || p.pos.x>16 || p.pos.z< -24)continue;
                if(quake && p.Ground.Distance(s.centre)>6+s.grade*5)continue;
                if(!quake && p.inside>=0)continue;
                Shelter(p,quake);
            }
        }

        Person NearestWitness(Spot centre)
        {
            Person who=null;
            float best=float.MaxValue;
            foreach(var p in active)
            {
                if(!p.Alive || p.IsCreature || p.foreigner)continue;
                float distance=p.Ground.Distance(centre);
                if(distance>=best)continue;
                best=distance;who=p;
            }
            return who??Hero;
        }

        void Shelter(Person p,bool quake)
        {
            NoLongerBusy(p);
            var s=Events;
            Spot centre=quake?Town.Concert:Wallet(p).house>=0?p.home:Town.At(Place.Inn);
            float a=(s.Draw(9)-4)*.85f,b=(s.Draw(5)-2)*.91f;
            Spot goal=Town.Nearest(centre+new Spot(a,b),5,PassableSites);
            if(Go(p,Intent.Shelter,goal,quake?"広場へ！":"風を避けよう。"))
            {
                p.next=Math.Min(s.until,Now+(quake?21:52+s.Draw(42))*Hz);
                p.feeling=Feeling.Afraid;p.moodUntil=Now+120*Hz;
            }
        }

        void TickDisaster()
        {
            var s=Events;
            bool quake=Here==EventKind.Quake;
            if(s.struck || Now-s.started<(quake?3:10)*Hz)return;
            s.struck=true;
            int sites=s.grade==3?6+s.Draw(3):s.grade==2?2+s.Draw(2):quake?s.Draw(2):0;
            var choices=new List<int>();
            for(int j=0;j<BuildingCount;j++)
                if(Available(j) && j!=(int)Place.Tower)choices.Add(j);
            choices.Sort((i,j)=>{
                int cmp=Town.Door(i).Distance(s.centre).CompareTo(Town.Door(j).Distance(s.centre));
                return cmp!=0?cmp:i.CompareTo(j);
            });
            var exposed=new List<Person>();
            foreach(var p in active)
            {
                if(!p.Alive || p.Infant || p.IsCreature || p.foreigner || p.army || p.manual ||
                   p.battle>=0 || p.party>=0 || p.rescuing>=0 || p.act==Intent.Fallen || p.pos.x>17)continue;
                float range=p.Ground.Distance(s.centre);
                if(range>5.2f+s.grade*3 && (quake || p.inside>=0))continue;
                exposed.Add(p);
            }
            for(int j=0;j<Math.Min(choices.Count,sites);j++)
                if(DamageSite(choices[j]))s.damage++;
            if(s.grade<2)return;
            // Serious wounds can occur in either class. Only the largest
            // disasters can kill, and some survivors must be able to rebuild.
            int cap=s.grade==3?Math.Min(5,exposed.Count/3):0;
            foreach(var p in exposed)
            {
                if(!p.Alive)continue;
                int risk=quake || p.inside<0?18:5;
                if(s.casualties<cap && s.Draw(100)<risk)
                {
                    if(p==King)WelcomeHeir(p);
                    Die(p,quake?Cause.Quake:Cause.Storm);s.casualties++;
                    continue;
                }
                if(s.Draw(100)<s.grade*16)
                {
                    p.hp=Math.Max(1,p.hp-p.maxHP*(10+s.Draw(30))/100);
                    p.feeling=Feeling.Afraid;p.moodUntil=Now+DayTicks/3;
                }
            }
        }
    }
}
