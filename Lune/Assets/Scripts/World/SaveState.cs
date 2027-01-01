using System.Collections.Generic;

namespace Lune
{
    // Called only at a simulation tick boundary. All mutable values are copied
    // before the writer starts. Journal entries, recollections, dispatches and
    // closed daily accounts are append-only records: copy each list, share its rows.
    public sealed partial class State
    {
        internal State CopyForSave()
        {
            var copy=(State)MemberwiseClone();
            copy.events=events?.Copy();
            copy.journal=new List<Entry>(journal);
            copy.freight=new List<Shipment>(freight);
            copy.people=people.ConvertAll(p=>p.CopyForSave());
            copy.purses=purses.ConvertAll(p=>p.CopyForSave());
            copy.shop=shop.CopyForSave();
            copy.stalls=stalls.ConvertAll(s=>s.CopyForSave());
            copy.companies=companies.ConvertAll(c=>c.CopyForSave());
            copy.encounters=encounters.ConvertAll(e=>e.CopyForSave());
            copy.army=army.CopyForSave();
            copy.court=court.CopyForSave();
            copy.rules=rules.CopyForSave();
            copy.works=works.ConvertAll(s=>s.CopyForSave());
            copy.deliberating=deliberating.ConvertAll(t=>t.CopyForSave());
            return copy;
        }
    }
    public sealed partial class Person
    {
        internal Person CopyForSave()
        {
            var copy=(Person)MemberwiseClone();
            copy.smithy=smithy?.Copy();
            copy.levels=(int[])levels.Clone();
            copy.experience=(int[])experience.Clone();
            copy.traits=(int[])traits.Clone();
            copy.adoptiveParents=(int[])adoptiveParents.Clone();
            copy.path=new List<Spot>(path);
            copy.approach=new List<Spot>(approach);
            copy.ties=ties.ConvertAll(r=>r.CopyForSave());
            copy.memories=new List<Recollection>(memories);
            return copy;
        }
    }
    public sealed partial class Relation
    {
        internal Relation CopyForSave()=>(Relation)MemberwiseClone();
    }
    public sealed partial class Purse
    {
        internal Purse CopyForSave()
        {
            var copy=(Purse)MemberwiseClone();
            copy.ledger=new List<Statement>(ledger);
            return copy;
        }
    }
    public sealed partial class Stock
    {
        internal Stock CopyForSave()
        {
            var copy=(Stock)MemberwiseClone();
            copy.amounts=(int[])amounts.Clone();
            copy.inbound=(int[])inbound.Clone();
            copy.prices=(int[])prices.Clone();
            copy.sold=(int[])sold.Clone();
            copy.due=(long[])due.Clone();
            return copy;
        }
    }
    public sealed partial class Host
    {
        internal Host CopyForSave()
        {
            var copy=(Host)MemberwiseClone();
            copy.contenders=new List<int>(contenders);
            copy.winners=new List<int>(winners);
            return copy;
        }
    }
    public sealed partial class Company
    {
        internal Company CopyForSave()
        {
            var copy=(Company)MemberwiseClone();
            copy.roster=new List<int>(roster);
            return copy;
        }
    }
    public sealed partial class Encounter
    {
        internal Encounter CopyForSave()
        {
            var copy=(Encounter)MemberwiseClone();
            copy.left=(int[])left.Clone();
            copy.right=(int[])right.Clone();
            return copy;
        }
    }
    public sealed partial class Rules
    {
        internal Rules CopyForSave()
        {
            var copy=(Rules)MemberwiseClone();
            copy.lifespan=(int[])lifespan.Clone();
            return copy;
        }
    }
    public sealed partial class Restoration
    {
        internal Restoration CopyForSave()=>(Restoration)MemberwiseClone();
    }
    public sealed partial class TurningPoint
    {
        internal TurningPoint CopyForSave()
        {
            var copy=(TurningPoint)MemberwiseClone();
            copy.options=(int[])options.Clone();
            return copy;
        }
    }
}
