using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        void Shopping()
        {
            var p=SelectedPerson;
            if(p==null || !p.manual || p.IsCreature || p.party>=0 || p.battle>=0){Close();return;}
            var wallet=World.Wallet(p);
            Sheet(p.name+" の買い物　　 "+wallet.gold.ToString("N0")+" G",
                "品物を選ぶとお店に向かいます。代金は店主から受け取るときに家計から支払います。",741,517,Mark.Hand);
            float x=pageX+24,w=pageW-48,y=pageY+100;
            float h=(pageH-207)/5f;
            void Header(string label,float a,float b)=>Text(label,x+w*a,y,w*b,23,13,Gold,0,1);
            Header("品物",.022f,.19f);Header("店主",.193f,.28f);Header("在庫",.46f,.11f);Header("単価",.593f,.12f);Header("手持ち",.714f,.1f);
            y+=28;
            foreach(int i in new[]{0,3,4,2,1})
            {
                var item=(TradeGood)i;
                Stock s=World.FindShop(p,item)??World.FindShop(p,item,-1,false,true);
                bool open=World.Trading(s);
                int owned=i switch{0=>p.hasSword?1:0,1=>wallet.pantry,2=>p.food,3=>p.hasArmour?1:0,_=>p.remedies};
                bool equipment=i==0||i==3;
                bool enough=s!=null&&wallet.gold>=s.Price(item);
                string reason=equipment && owned!=0?"所持済み":s==null?"品切れ":!enough?"予算不足":"";
                Rect(x,y,w,h-6,Night,7);
                Text(Settings.Goods[i],x+w*.022f,y,w*.17f,h-6,16,Paper,0,1);
                Text(s==null?"—":Get(s.owner).name,x+w*.193f,y+1,w*.26f,h*.43f,14,Paper);
                Text(s==null?"入荷待ち":open?"営業中":"店主が不在",x+w*.193f,y+h*.403f,w*.255f,h*.43f,12,open?Mint:Pale);
                Text(s==null?"—":s.Count(item).ToString(),x+w*.46f,y,w*.108f,h-6,15,Paper);
                Text(s==null?"—":s.Price(item)+" G",x+w*.593f,y,w*.12f,h-6,15,Gold);
                Text(owned.ToString(),x+w*.723f,y,w*.1f,h-6,15,Paper);
                if(reason!="")Text(reason,x+w*.816f,y,w*.16f,h-6,14,Pale,1);
                else Tag(open?"店へ行く":"待ちに行く",x+w*.818f,y+5,w*.16f,h-16,Button.Purchase,i,open);
                y+=h;
            }
            Text("食材は最大3食、携帯食は最大2食をまとめて買います。",x,pageY+pageH-66,w-160,41,13,Pale);
            Tag("行動に戻る",x+w-141,pageY+pageH-66,141,40,Button.Act,p.id);
        }
    }
}
