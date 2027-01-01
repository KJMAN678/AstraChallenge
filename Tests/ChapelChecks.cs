using System;
using System.Linq;
using Lune;
using Lune.Play;

static partial class Program
{
    static void ChapelChecks()
    {
        var w=new World(Scenario.Kingdom,DefeatSeed);
        Tick(w,185);
        var alan=w.PersonAt(14);
        Check(w.RecoveryOf(alan)==RevivalStage.Awaiting && w.MissingFee(alan)==21,"wait for a rescue");
        // The distance to the patient depends on where the day took Mira.
        // Check both transitions by their original deadlines, including travel.
        while(w.Now<235*World.Hz && w.RecoveryOf(alan)==RevivalStage.Awaiting)w.Step();
        Check(w.RecoveryOf(alan)==RevivalStage.Search && alan.carrier==w.Mage.id && w.Mage.act==Intent.Rescue,
              "search on foot");
        var start=w.Mage.pos;
        while(w.Now<240*World.Hz && w.RecoveryOf(alan)==RevivalStage.Search)w.Step();
        Check(w.RecoveryOf(alan)==RevivalStage.Transport && alan.carrier==w.Mage.id &&
              start.Distance(w.Mage.pos)>.01f && w.Mage.pos.Distance(alan.pos)<1.33f,"cart in motion");
        var loaded=Clone(w);
        for(int t=0;t<300*World.Hz && !(w.Data.revivals==3 && alan.inChapel && w.OnCall()!=null);t++)
        {w.Step();loaded.Step();}
        Check(w.Data.rescued==4 && w.Data.revivals==3 && w.RecoveryOf(alan)==RevivalStage.Church &&
            w.OnCall()!=null && w.MissingFee(alan)==21 && !w.Sponsor(alan,21),"no involuntary payment at altar");
        Check(w.Data.eventCount==loaded.Data.eventCount && loaded.PersonAt(14).inChapel,"transport resolves after reload");

        // Do nothing. The guild may wait up to the exact deadline, but never past it.
        var old=loaded.PersonAt(14);
        while(loaded.Now<old.diedAt+World.RevivalLimit)loaded.Step();
        Check(loaded.CanReturn(old) && loaded.RescuePending(old),"inclusive deadline");
        loaded.Step();
        Check(loaded.RecoveryOf(old)==RevivalStage.Expired && !loaded.Sponsor(old,21),"expiry with no assistance");
        Check(loaded.RecoveryOf(loaded.Hero)==RevivalStage.None,"healthy onlooker");

        var payer=w.Hero;
        Check(w.Possess(payer.id) && w.MaySupport(alan,payer),"an independent adult can offer to help");
        // The returning adventurer can be a rescuer himself. Walk him just
        // outside the church if he has already delivered another casualty.
        var porch=Town.At(Place.Church);
        if(payer.pos.Distance(porch)<=1.83f)
        {
            Check(w.Direct(Town.Start),"walk away from the altar");
            for(int i=0;i<6*World.Hz && payer.pos.Distance(porch)<=1.83f;i++)w.Step();
        }
        Check(payer.pos.Distance(porch)>1.83f && !w.Sponsor(alan,21),"offer requires local presence");
        const int width=1040,height=660;
        var g=new Game(Scenario.Kingdom);
        g.SetWorld(w);
        void Frame()=>g.Frame(0,width,height);
        void Tap(string label)
        {
            var item=g.Hud.FirstOrDefault(a=>a.kind==1 && a.text==label);
            Check(item.text!=null,"available control "+label);
            for(int k=1;k<=2;k++)g.Input(k,item.x+item.w/2,item.y+item.h/2,0,0);
            Frame();
        }
        g.Input(5,0,0,0,'p');Frame();
        Tap("救助中");Tap("アラン");Tap("救助状況");
        Check(g.Hud.Any(c=>c.text?.Contains("不足 21G")==true),"exact cost on the relief page");
        var balance=w.Wallet(payer).gold;
        Tap("教会に向かう");
        Check(w.Wallet(payer).gold==balance && w.Wallet(alan).gold==29,"trip does not charge anyone");
        for(int k=0;k<World.DayTicks && (!payer.Reached||w.OnCall()==null);k++)w.Step();
        var priest=w.OnCall();
        Check(priest!=null && payer.pos.Distance(Town.At(Place.Church))<1.83f,"the donor arrived");
        int gold=w.Data.purses.Sum(a=>a.gold);
        int before=w.Wallet(payer).gold,clergy=w.Wallet(priest).gold;
        Check(!w.Sponsor(alan,22) && !w.Sponsor(alan,20) && !w.Sponsor(alan,-1),"stale amount refused");
        var delayed=Clone(w);
        var recipient=delayed.PersonAt(14);
        delayed.Wallet(recipient).Credit(1);
        Check(!delayed.Sponsor(recipient,21) && delayed.Wallet(recipient).gold==30,"a family receipt invalidates a stale quote");
        var poor=Clone(w);
        poor.Wallet(poor.Hero).gold=20;
        Check(!poor.Sponsor(poor.PersonAt(14),21) && poor.Wallet(poor.PersonAt(14)).gold==29,"no partial payments");
        var gone=Clone(w);
        foreach(var p in gone.Living)if(p.job==Profession.Priest)p.pos=Town.Trail;
        Check(!gone.Sponsor(gone.PersonAt(14),21) && gone.Wallet(gone.Hero).gold==before,"no priest, no charge");
        Frame();
        Tap("21Gを負担して蘇生");
        Check(alan.Alive && g.Following==alan.id && w.Data.revivals==4 && !w.Sponsor(alan,21),"revive once and focus");
        Check(w.Data.purses.Sum(a=>a.gold)==gold && w.Wallet(payer).gold==before-21 &&
            w.Wallet(alan).gold==0 && w.Wallet(priest).gold==clergy+50,"split the fee without minting money");
        Check(alan.Recalls(payer.id,MemoryKind.Rescued)&&alan.Recalls(priest.id,MemoryKind.Rescued),"both helpers remembered");
        var restored=Clone(w);
        Check(restored.PersonAt(14).Recalls(payer.id,MemoryKind.Rescued)&&restored.Data.journal.Any(e=>
            e.Includes(14)&&e.Includes(payer.id)&&e.Includes(priest.id)&&e.line.Contains("21G")),"link donor, patient, and priest across save");
        Console.WriteLine($"Chapel • {payer.name} -21G, {alan.name} -29G, {priest.name} +50G. Restored memories at {w.Now/(double)World.Hz:F2}s, expiry without help at {loaded.Now/(double)World.Hz:F2}s");
    }
}
