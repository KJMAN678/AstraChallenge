using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        bool specialMarket;
        int marketSite=-1;
        void OpenMarket(int actor,int site=-1)
        {
            Select(actor);specialMarket=false;marketSite=site;Show(Page.Market);
        }
        void Shopping()
        {
            var p=SelectedPerson;
            if(!World.Possessing(p) || p.IsCreature || p.party>=0 || p.battle>=0){Close();return;}
            var counter=marketSite<0?null:World.Shop(marketSite);
            if(marketSite>=0 && (counter==null || counter.closed || !World.Available(marketSite) || counter.owner<0 || counter.owner==p.id))
            {Close();Message("この店では今は買い物ができません");return;}
            var wallet=World.Wallet(p);
            Sheet(p.name+" の買い物　　 "+wallet.gold.ToString("N0")+" G",
                counter==null?"品物を選ぶとお店に向かいます。代金は店主から受け取るときに家計から支払います。":
                Town.Houses[marketSite].name+"　／　この店で受け取るときに支払います。留守なら少し待ちます。",741,517,Mark.Hand);
            float x=pageX+24,w=pageW-48,y=pageY+100;
            if(counter==null || counter.Carries(TradeGood.Sword))Tag(specialMarket?"通常商品へ":"開発装備へ",pageX+pageW-206,pageY+15,130,37,Button.MarketClass);
            float h=(pageH-207)/(specialMarket?4f:5f);
            void Header(string label,float a,float b)=>Text(label,x+w*a,y,w*b,23,13,Gold,0,1);
            Header("品物",.022f,.19f);Header("店主",.193f,.28f);Header("在庫",.46f,.11f);Header("単価",.593f,.12f);Header(specialMarket?"効果":"手持ち",.714f,.1f);
            y+=28;
            foreach(int i in specialMarket?new[]{5,6,7,8}:new[]{0,3,4,2,1})
            {
                var item=(TradeGood)i;
                Stock s=counter??World.FindShop(p,item)??World.FindShop(p,item,-1,false,true);
                if(counter!=null && !counter.Carries(item))continue;
                bool open=World.Trading(s);
                int owned=i switch{0=>p.hasSword?1:0,1=>wallet.pantry,2=>p.food,3=>p.hasArmour?1:0,_=>p.remedies};
                bool equipment=Equipment.IsGear(item);
                bool enough=s!=null&&wallet.gold>=s.Price(item);
                string reason=equipment && !p.Improves(item)?"所持済み":s==null || s.Count(item)<=0?"品切れ":!enough?"予算不足":"";
                Rect(x,y,w,h-6,Night,7);
                Text(Settings.Goods[i],x+w*.022f,y,w*.17f,h-6,16,Paper,0,1);
                Text(s==null?"—":Get(s.owner).name,x+w*.193f,y+1,w*.26f,h*.43f,14,Paper);
                Text(s==null?"入荷待ち":open?"営業中":"店主が不在",x+w*.193f,y+h*.403f,w*.255f,h*.43f,12,open?Mint:Pale);
                Text(s==null?"—":s.Count(item).ToString(),x+w*.46f,y,w*.108f,h-6,15,Paper);
                Text(s==null?"—":s.Price(item)+" G",x+w*.593f,y,w*.12f,h-6,15,Gold);
                Text(specialMarket?Equipment.Effect(item):owned.ToString(),x+w*.723f,y,w*.1f,h-6,15,Paper);
                if(reason!="")Text(reason,x+w*.816f,y,w*.16f,h-6,14,Pale,1);
                else Tag(open?"店へ行く":"待ちに行く",x+w*.818f,y+5,w*.16f,h-16,Button.Purchase,i,open);
                y+=h;
            }
            Text(specialMarket?"通常装備との差です。購入すると同じ部位の装備を更新します。":"食材は最大3食、携帯食は最大2食をまとめて買います。",x,pageY+pageH-66,w-160,41,13,Pale);
            Tag("行動に戻る",x+w-141,pageY+pageH-66,141,40,Button.Act,p.id);
        }
    }
}
