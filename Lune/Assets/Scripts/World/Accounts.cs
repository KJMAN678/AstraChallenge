using System;
using System.Collections.Generic;

namespace Lune
{
    [Serializable] public sealed class Statement
    {
        public int day,revenue,outlay,goods,lodging,upkeep,leisure,balance;
    }
    public sealed partial class Purse
    {
        public List<Statement> ledger=new List<Statement>();
        public int recordedIn,recordedOut,goodsToday,rentToday,leisureToday;
    }
    public sealed partial class State
    {
        public long livingExpenses,bequests;
        public int improvementFund;
    }
    public sealed partial class World
    {
        // Daily purchases of everyday goods, clothes and repairs only use disposable money.
        // The home keeps food, rent, an emergency reserve, and operating cash for its business.
        readonly HashSet<int> occupied=new HashSet<int>();
        public int KeepAtHome(Purse purse)
        {
            int reserve=Reserve(purse)+Settings.EmergencyMoney;
            foreach(var p in active)
            {
                if(p.family!=purse.id || !p.Alive || !p.CanWork)continue;
                if(p.job==Profession.Merchant)reserve+=p.shop==3||p.shop==15?110:185;
                if(p.job==Profession.Smith)reserve+=30;
            }
            return reserve;
        }
        void FinishDay()
        {
            occupied.Clear();
            foreach(var p in active)
            {
                if(!p.Alive||p.IsCreature || !occupied.Add(p.family))continue;
                var wallet=Wallet(p);
                int due=wallet.housing==Housing.Lodging?Settings.Lodging:wallet.housing==Housing.Rent?Settings.DailyRent:0;
                if(due>0)
                {
                    int pay=Math.Min(wallet.gold,due+Math.Min(wallet.expensesDue,due));
                    wallet.Debit(pay);wallet.rentPaid+=pay;wallet.expensesDue+=due-pay;
                    wallet.rentToday+=pay;
                }
                int disposable=Math.Max(0,wallet.gold-KeepAtHome(wallet));
                int repairs=(int)(disposable*(.057f-.027f*p.thrift));
                if(repairs>0 && wallet.Debit(repairs))
                {
                    Data.livingExpenses+=repairs;
                    // The town reinvests part of what the workshops earn in empty plots.
                    Data.improvementFund=Math.Min(Settings.BuyHouse*3,Data.improvementFund+repairs/4);
                }
                if(wallet.ledger.Count>=12)wallet.ledger.RemoveAt(0);
                wallet.ledger.Add(new Statement{day=Day-1,revenue=wallet.earned-wallet.recordedIn,
                    outlay=wallet.spent-wallet.recordedOut,balance=wallet.gold,goods=wallet.goodsToday,
                    lodging=wallet.rentToday,upkeep=repairs,leisure=wallet.leisureToday});
                wallet.recordedIn=wallet.earned;wallet.recordedOut=wallet.spent;
                wallet.goodsToday=wallet.rentToday=wallet.leisureToday=0;
            }
            SettleEmptyHomes();
        }

        void SettleEmptyHomes()
        {
            // Do not liquidate a home while a resident could still be brought to the church.
            foreach(var body in Data.people)
                if(!body.IsCreature && CanReturn(body))occupied.Add(body.family);
            foreach(var body in Data.people)
            {
                if(body.Alive || body.IsCreature || occupied.Contains(body.family))continue;
                var estate=Wallet(body);int amount=estate.gold;
                if(amount<=0)continue;
                Person heir=null;
                foreach(var person in active)
                {
                    if(!person.Alive || person.IsCreature || person.family==body.family)continue;
                    if(person.father==body.id || person.mother==body.id){heir=person;break;}
                    if(heir==null && (body.mother==person.id || body.father==person.id))heir=person;
                }
                if(!estate.Debit(amount))continue;
                if(heir!=null)
                {
                    var fund=Wallet(heir);
                    fund.Credit(amount);fund.pantry+=estate.pantry;
                    Data.bequests+=amount;
                    Note(Fact.Move,heir,$"{heir.name}が{body.name}の残した{amount}Gを受け継いだ。",body);
                }
                else Data.improvementFund=Math.Min(Settings.BuyHouse*3,Data.improvementFund+amount);
                estate.pantry=0;estate.house=-1;estate.housing=Housing.Own;estate.evacuatedFrom=-1;
            }
        }
        void Recreation(Person p,int fee)
        {
            var wallet=Wallet(p);
            if(wallet.gold>KeepAtHome(wallet)+fee && wallet.Debit(fee))wallet.leisureToday+=fee;
        }
    }
}
