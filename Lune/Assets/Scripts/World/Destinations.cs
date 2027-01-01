namespace Lune
{
    public sealed partial class World
    {
        // Clicks use the same doors, work sites, costs and arrival code as daily life.
        // Check again on selection: shops can change hands while the menu is open.
        public bool CanUseSite(Person p,int site,Intent activity)
        {
            if(!CanDirect(p) || p.party>=0 || p.rescuing>=0 || p.IsCreature || p.Infant ||
               (uint)site>=BuildingCount || !Available(site))return false;
            switch(activity)
            {
                case Intent.Eat:return site==(int)Place.Inn && Wallet(p).gold>=8;
                case Intent.Sleep:return site==Wallet(p).house;
                case Intent.Cook:return site==Wallet(p).house && Wallet(p).pantry>0;
                case Intent.Bath:return site==(int)Place.Bath;
                case Intent.Toilet:return site==(int)Place.Toilet;
                case Intent.Tend:return OwnStore(p)?.building==site;
                case Intent.Forge:return site==(int)Place.Forge && CanDevelop(p);
                case Intent.Pray:return site==(int)Place.Church && p.CanWork && !p.army && p.job==Profession.Priest;
                case Intent.Study:return site==(int)Place.Guild && p.CanWork && !p.army && p.job==Profession.Mage;
                case Intent.Perform:return site==(int)Place.Inn && p.CanWork && !p.army && p.job==Profession.Bard;
                default:return false;
            }
        }

        bool DirectTravel(Person p,Intent intent,Spot at,int site=-1)
        {
            TakeControl(p);NoLongerBusy(p);
            if(p.id<3)Data.living=true;
            TravelTo(p,intent,at,null,site);
            if(p.act==Intent.Travel)return true;
            FinishDirection(p);return false;
        }

        public bool DirectSite(int site,Intent activity)
        {
            var p=PersonAt(Data.controlled);
            if(!CanUseSite(p,site,activity))return false;
            var at=activity switch{
                Intent.Tend=>AtShop(site),Intent.Eat=>Town.Inn,Intent.Perform=>Town.Inn,
                Intent.Sleep=>p.home,Intent.Cook=>p.home,_=>Town.Door(site)};
            return DirectTravel(p,activity,at,site);
        }

        public bool DirectSquare(bool perform)
        {
            var p=PersonAt(Data.controlled);
            if(!CanDirect(p) || p.Infant || perform && (p.job!=Profession.Bard || !p.CanWork || p.army))return false;
            return DirectTravel(p,perform?Intent.Perform:Intent.Play,Town.Concert);
        }

        bool FreeMark(Person p,Spot mark)
        {
            if(!Town.Walkable(mark,PassableSites))return false;
            foreach(var other in active)
            {
                if(other==p)continue;
                if(other.act==Intent.Travel && other.plan==Intent.Train && other.target.Distance(mark)<.55f ||
                   other.act==Intent.Train && other.pos.Distance(mark)<.55f)return false;
            }
            return true;
        }

        public bool CanDrill(Person p,CastlePlan yard)
        {
            if(!CanDirect(p) || !p.CanWork || p.party>=0)return false;
            if(yard==null)return p.job==Profession.Warrior && !p.army;
            return IsRealm && p.army==yard.dark && (yard.dark || Available((int)Place.Castle)) &&
                p.hasSword && p.equipped && (p.job==Profession.Guard || p.job==Profession.Warrior || p.job==Profession.Hero);
        }

        public bool DirectDrill(CastlePlan yard,int post=-1)
        {
            var p=PersonAt(Data.controlled);
            if(!CanDrill(p,yard))return false;
            Spot mark;
            if(yard!=null)
            {
                int side=p.pos.x<yard.training.x?-1:1;
                mark=yard.training+new Spot(side*.92f,-.52f);
                if(!FreeMark(p,mark))mark=yard.training+new Spot(-side*.92f,-.52f);
            }
            else if(post<0){if(!TryTrainingPlace(p,out mark))return false;}
            else if(post<Town.Posts)mark=Town.Mark(post,p.Stature);
            else return false;
            return FreeMark(p,mark) && DirectTravel(p,Intent.Train,mark);
        }

        public bool DirectThrone(CastlePlan court)
        {
            var p=PersonAt(Data.controlled);
            return IsRealm && court!=null && CanDirect(p) && p==(court.dark?Ruler:King) &&
                (court.dark || Available((int)Place.Castle)) && DirectTravel(p,Intent.Rest,court.throne);
        }
    }
}
