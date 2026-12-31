using System;
using System.Linq;
using Lune;

static partial class Program
{
    static void Openings()
    {
        var w=new World(Scenario.Village);
        Check(w.InviteVolunteer()==null,"ordinary family professions stay intact");
        var student=w.PersonAt(12);
        w.Data.living=true;
        student.dream=Dream.Protect;student.talent=Talent.Defender;student.courage=.99f;
        student.traits[2]=student.traits[3]=student.traits[4]=6;
        var guards=w.Living.Where(p=>p.job==Profession.Guard).ToArray();
        foreach(var guard in guards)w.Die(guard,Cause.Age);
        foreach(var p in w.Living)if(p!=student && !p.army){p.courage=.1f;p.dream=Dream.Friends;}
        w.Possess(student.id);Check(w.InviteVolunteer()==null,"no recruiting a controlled resident");w.Release();
        Check(w.InviteVolunteer()==student && student.job==Profession.Mage && student.aspiring==Profession.Guard &&
            student.wantsJob && !w.CanUse(student,Skill.Return),"volunteer remains a mage before passing");
        Check(w.InviteVolunteer()==null,"single open application");
        Tick(w,125);
        Check(student.job==Profession.Mage && student.wantsJob && student.vitality>6,"first guard exam fails at low ability");
        w=Clone(w);student=w.PersonAt(student.id);
        Tick(w,1250);
        Check(student.job==Profession.Guard && student.vitality==9 && !student.wantsJob && student.levels[(int)Profession.Mage]>=1,
            "student trains, qualifies and keeps old level");
        var haunted=new World(Scenario.Village);
        foreach(var guard in haunted.Living.Where(p=>p.job==Profession.Guard))haunted.Die(guard,Cause.Combat);
        haunted.Mage.dream=Dream.Protect;
        Check(haunted.InviteVolunteer()==null,"leave time for revival before recruiting");
        var chapel=new World(Scenario.Village);
        chapel.Die(chapel.PersonAt(4),Cause.Age);
        chapel.PersonAt(12).Remember(4,MemoryKind.Rescued,0,0);
        var acolyte=chapel.InviteVolunteer();
        Check(acolyte==chapel.PersonAt(12) && acolyte.aspiring==Profession.Priest && acolyte.job!=Profession.Priest,
            "a memory of rescue motivates a priestly vocation");
        Console.WriteLine("Openings • single application, rescue period, voluntary career, failing an exam, retraining and old levels passed");
    }
}
