using System;

namespace Lune
{
    public sealed partial class Company
    {
        // The pursued leader's ID plus one. Zero is safe for pre-truce saves.
        // Company slots, unlike resident IDs, can be recycled during a chase.
        public int pursuit;
        public bool recalled, pursued;
        public bool Pursuing=>pursuit>0;
        internal bool FromFort=>mission==Mission.Raid || mission==Mission.Patrol && !royalOrder;
    }
    public sealed partial class World
    {
        // The town side of the bridge and the forecourt of the fortress are
        // sanctuaries. Neither a chase nor a new encounter crosses this line.
        internal bool ReachedSafety(Person p)=>p.army?
            p.Ground.Distance(Town.Citadel)<3.6f || Town.CourtAt(p.Ground,PassableSites)==CastlePlan.Black:
            p.Ground.x<=Town.NearBank;

        void ReturnFromField(Company c)
        {
            // Chasers have left their itinerary. Pick the next marker in the
            // direction of home from their current position, never the old goal.
            if(c.alarm){StandDown(c);c.alarm=false;}
            c.pursuit=0;c.retreat=true;c.stage=Journey.Returning;
            float x=PersonAt(c.leader).pos.x;
            var road=Town.Waystones;
            if(c.FromFort)
            {
                c.waypoint=0;
                while(c.waypoint<road.Length-1 && road[c.waypoint].x<=x)c.waypoint++;
            }
            else
            {
                c.waypoint=road.Length-1;
                while(c.waypoint>=0 && road[c.waypoint].x>=x)c.waypoint--;
            }
            MoveParty(c);
        }

        void OrderPursuit(bool dark)
        {
            if(OpeningUnderway)return;
            for(int i=0;i<Data.companies.Count;i++)
            {
                var column=Data.companies[i];
                if(!column.recalled || column.pursued || column.stage!=Journey.Returning || column.FromFort==dark)continue;
                var target=PersonAt(column.leader);
                if(!target.CanFight || ReachedSafety(target))continue;
                var pursuers=FindPursuers(dark,target);
                if(pursuers==null)continue;
                column.pursued=true;
                if(pursuers.alarm){StandDown(pursuers);pursuers.alarm=false;}
                pursuers.stage=Journey.Going;pursuers.pursuit=target.id+1;
                var lead=PersonAt(pursuers.leader);
                lead.Think("退く部隊を追え！",Now);
                Note(Fact.Truce,lead,lead.name+"の部隊が、撤退中の"+target.name+"たちを追い始めた。",target)
                    .With(pursuers.roster.ToArray(),column.roster.ToArray());
                FollowColumn(pursuers);
            }
        }

        Company FindPursuers(bool dark,Person target)
        {
            // Redirect a column already advancing before calling up reserves.
            // Never divert an explicit player order to lead a pursuit.
            Company squad=null;
            float best=float.MaxValue;
            foreach(var team in Data.companies)
            {
                if(team.FromFort!=dark || team.playerOrder || team.Pursuing || team.recalled ||
                   !team.royalOrder && team.mission!=Mission.Raid || team.stage!=Journey.Going ||
                   team.roster.Exists(id=>PersonAt(id).manual || !PersonAt(id).CanFight))continue;
                float d=PersonAt(team.leader).Ground.Distance(target.Ground);
                if(d<best){squad=team;best=d;}
            }
            if(squad!=null)return squad;
            bool Ready(Person p)=>AvailableForOrders(p,dark) && p.act!=Intent.Council && p.gathering<0 &&
                p.hunger<.9f && p.tired<.9f && p.posting==Posting.Free;
            Person first=null;
            foreach(var p in active)
            {
                if(!Ready(p))continue;
                float d=p.Ground.Distance(target.Ground);
                if(d<best){best=d;first=p;}
            }
            if(first==null)return null;
            squad=FormCompany(first,Mission.Patrol);
            squad.royalOrder=!dark;
            foreach(var p in active)
            {
                if(squad.roster.Count==4)break;
                if(!Ready(p) || p.pos.Distance(first.pos)>3.7f)continue;
                squad.roster.Add(p.id);p.party=squad.id;
            }
            return squad;
        }

        void FollowColumn(Company chase)
        {
            var target=PersonAt(chase.pursuit-1);
            var column=Party(target);
            var lead=PersonAt(chase.leader);
            if(!TrucePending || !AutoAttack(chase.FromFort) || column==null || !column.recalled ||
               column.stage!=Journey.Returning || !target.CanFight || !lead.CanFight || ReachedSafety(target))
            {
                if(target!=null && target.Alive && ReachedSafety(target))
                    Note(Fact.Truce,target,target.name+"たちが"+(target.army?"黒曜城":"町")+"に逃げ込み、追撃が終わった。",lead);
                ReturnFromField(chase);
                return;
            }
            if(lead.manual)return;
            // Check contact and line of sight using current positions. A
            // movement destination alone can never start a battle.
            if(lead.Ground.Distance(target.Ground)<=1.96f && Town.Clear(lead.Ground,target.Ground,PassableSites) &&
               BeginEncounter(chase.roster.ToArray(),column.roster.ToArray())!=null)
            {
                Note(Fact.Truce,lead,lead.name+"が"+target.name+"の部隊に追いつき、再び戦闘が始まった。",target)
                    .With(chase.roster.ToArray(),column.roster.ToArray());
                return;
            }
            for(int i=0;i<chase.roster.Count;i++)
            {
                var p=PersonAt(chase.roster[i]);
                if(!p.CanFight || p.manual || p.battle>=0)continue;
                var slot=Formation[i];
                var goal=Town.Nearest(target.Ground+new Spot(slot.x*(target.army?1:-1),slot.z),3,PassableSites);
                if(p.act==Intent.March && !p.Reached && p.target.Distance(goal)<.63f)continue;
                NoLongerBusy(p);
                Go(p,Intent.March,goal);
            }
        }
    }
}
