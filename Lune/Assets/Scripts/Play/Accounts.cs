using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static readonly string[] headings={"日付","収入","支出","買い物","家賃","娯楽","手入れ","残高"};
        void Accounts()
        {
            var p=SelectedPerson;
            if(p==null||p.IsCreature){Close();Message("人の暮らしを選ぶと家計を見られます");return;}
            var pot=World.Wallet(p);
            int members=0;
            foreach(var other in World.Living)if(other.family==p.family)members++;
            string place=World.Address(pot);
            Sheet(p.name+" の家計",$"{place}　／　同居 {members}人　　 備蓄の食材 {pot.pantry}食分　　 家賃の未払い {pot.expensesDue:N0}G",779,611,Mark.Book);
            float x=pageX+25,y=pageY+102,w=pageW-50;
            float part=w/3;
            void Total(int col,string label,int value,int tint)
            {
                float left=x+col*part;
                Rect(left,y,part-5,64,Night,7);
                Text(label,left+14,y+5,part-24,23,12,Pale);
                Text(value.ToString("N0")+" G",left+14,y+25,part-26,34,20,tint,0,2);
            }
            Total(0,"いま使えるお金",pot.gold,Gold);
            Total(1,"今日の収入",pot.earned-pot.recordedIn,Mint);
            Total(2,"今日の支出",pot.spent-pot.recordedOut,0xf5ad88);
            y+=72;
            Text("直近の家計簿",x,y,w*.45f,29,16,Paper,0,1);
            Text("支出のうち、日々の主な内訳を表示　／　単位 G",x+w*.33f,y,w*.67f-5,29,13,Pale,2);
            y+=35;
            float col=(w-100)/7;
            int rows=Math.Max(1,(int)((pageH-351)/36));
            int n=pot.ledger.Count;
            offset=Math.Clamp(offset,0,Math.Max(0,n-1));
            void Cells(Statement s)
            {
                string date=s==null?headings[0]:(s.day/12+1)+"年 "+Terms.Seasons[s.day/3%4]+(s.day%3+1)+"日";
                Text(date,x+10,y,98,31,13,s==null?Gold:Paper,0,1);
                for(int j=1;j<8;j++)
                {
                    int amount=s==null?0:j switch{1=>s.revenue,2=>s.outlay,3=>s.goods,4=>s.lodging,5=>s.leisure,6=>s.upkeep,_=>s.balance};
                    string label=s==null?headings[j]:amount==0?"—":amount.ToString("N0");
                    Text(label,x+92+(j-1)*col,y,col-5,31,13,s==null?Gold:j==1?Mint:j==2?0xf5ad88:j==7?Paper:Pale,2);
                }
            }
            Cells(null);y+=32;
            for(int j=0;j<rows && j+offset<n;j++)
            {
                if(j%2==0)Rect(x,y,w-4,31,Night,4,.68f);
                Cells(pot.ledger[n-1-j-offset]);y+=36;
            }
            if(n==0)Text("最初の一日を終えると、ここに収支が記されます。",x,y,w,66,15,Pale,1);
            Text("手入れは、生活費と商いの準備金を除いた余裕から支払う衣服や家財の費用です。",x,pageY+pageH-105,w,29,13,Pale);
            Navigation(n,rows,n==0?"日ごとの記録を12日分保管":$"{offset+1} – {Math.Min(n,offset+rows)}   /   {n}日分");
            Tag("人物詳細へ",x+w*.36f,pageY+pageH-60,w*.26f,36,Button.Details,p.id);
        }
    }
}
