using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        TradeGood orderGood;
        int orderCount;
        string receipt="";
        void StockClick(Button button,int value)
        {
            var p=SelectedPerson;
            var s=World.OwnStore(p);
            if(s==null || !World.Possessing(p)){Close();return;}
            receipt="";
            switch(button)
            {
                case Button.Stockroom:
                    orderGood=s.Carries(TradeGood.Sword)?TradeGood.Sword:TradeGood.Groceries;
                    orderCount=1;Show(Page.Stockroom);return;
                case Button.StockClass:
                    orderGood=Equipment.Special(orderGood)?TradeGood.Sword:TradeGood.SteelBlade;
                    orderCount=1;return;
                case Button.StockGood:orderGood=(TradeGood)value;orderCount=1;return;
                case Button.StockCount:orderCount=Math.Clamp(orderCount+value,1,99);return;
                case Button.StockOrder:
                    bool ordered=World.OrderForShop(orderGood,orderCount,value);
                    receipt=ordered?Settings.Goods[(int)orderGood]+orderCount+"点を"+(value<0?"発注しました":"入荷しました"):
                        "在庫と資金をお確かめください";
                    if(ordered)orderCount=1;
                    break;
            }
        }

        void Stockroom()
        {
            var p=SelectedPerson;
            var shop=World.OwnStore(p);
            if(shop==null || !World.Possessing(p) || !shop.Carries(orderGood)){Close();return;}
            int gold=World.Wallet(p).gold;
            Sheet(World.BuildingName(p.shop)+"　仕入れ　／　家計 "+gold+" G",
                "地元の鍛冶屋からは即納。町外の品は通常1日後に届きます。嵐の間は入荷が遅れます。",750,516,Mark.Hand);
            float x=pageX+26,w=pageW-52,y=pageY+101;
            bool weapon=shop.Carries(TradeGood.Sword),special=Equipment.Special(orderGood);
            if(weapon)Tag(special?"通常商品へ":"開発装備へ",x+w-182,pageY+15,141,37,Button.StockClass);
            float step=(pageH-259)/(special?5:4);
            Text("取扱商品",x,y,w*.26f,23,13,Gold);
            Text("店頭在庫",x+w*.28f,y,w*.18f,23,13,Gold);
            Text("売値 / 点",x+w*.47f,y,w*.16f,23,13,Gold);
            Text(special?"工房の在庫":"入荷予定",x+w*.66f,y,w*.34f,23,13,Gold);
            y+=26;
            for(int i=0;i<Settings.Goods.Length;i++)
            {
                var item=(TradeGood)i;
                if(!shop.Carries(item) || special!=Equipment.Special(item))continue;
                bool chosen=item==orderGood;
                Rect(x,y,w,step-5,chosen?Jade:Night,6);
                Area(x,y,w,step-5,Button.StockGood,i);
                Text((chosen?"◆  ":"　 ")+Settings.Goods[i],x+12,y,w*.27f-10,step-5,16,chosen?Gold:Paper,0,1);
                Text(shop.Count(item)+" 点",x+w*.28f,y,w*.17f,step-5,15);
                Text(shop.Price(item)+" G",x+w*.47f,y,w*.17f,step-5,15);
                int minutes=(int)Math.Ceiling(Math.Max(0,shop.due[i]-World.Now)*1440d/World.DayTicks);
                string when=minutes>0?$"あと {minutes/60}時間{minutes%60}分":World.Storming?"嵐で遅延":"到着間近";
                Text(special?(World.Supplier(item)?.Finished(item)??0)+" 点":shop.inbound[i]==0?"—":shop.inbound[i]+"点　"+when,x+w*.66f,y,w*.34f-6,step-5,14,Mint);
                y+=step;
            }
            y+=5;
            Line(x,y,x+w,y,Smoke);
            int unit=World.Wholesale(orderGood),total=orderCount*unit;
            y+=10;
            Text(Settings.Goods[(int)orderGood]+"　"+unit+" G / 点",x,y,w*.32f,40,16,Gold,0,1);
            float m=x+w*.34f;
            Tag("−",m,y,38,38,Button.StockCount,-1);
            Text(orderCount+" 点",m+38,y,72,38,16,Paper,1,1);
            Tag("＋",m+110,y,38,38,Button.StockCount,1);
            Tag("＋5",m+154,y,48,38,Button.StockCount,5);
            Text("合計 "+total+" G",x+w*.7f,y,w*.3f,40,17,total>gold?Clay:Gold,2,1);
            y+=48;
            var smith=World.Supplier(orderGood);
            float half=(w-12)/2;
            bool related=smith!=null && smith.family==p.family;
            string local=smith==null?"鍛冶屋に在庫なし":orderCount>smith.Finished(orderGood)?"完成品は "+smith.Finished(orderGood)+" 点まで":
                !related && total>gold?"資金不足":"";
            if(weapon)
            {
                if(local=="")Tag(smith.name+"から即納"+(related?"  家族内で無料":"  "+total+" G"),x,y,half,44,Button.StockOrder,smith.id,true);
                else Text(local,x,y,half,44,15,Pale,1);
            }
            float left=weapon?x+half+12:x,len=weapon?half:w;
            string error=special?"工房限定":shop.inbound[(int)orderGood]>0?"町外に発注済み":total>gold?"資金不足":"";
            if(error=="")Tag("町外へ発注　"+total+" G",left,y,len,44,Button.StockOrder,-1,!weapon);
            else Text(error,left,y,len,44,15,Pale,1);
            float bottom=pageY+pageH-61;
            Text(receipt!=""?receipt:smith!=null?"工房に完成品 "+smith.Finished(orderGood)+" 点"+(special?"　／　"+Equipment.Effect(orderGood):"　／　剣・防具で共用"):special?"地元の鍛冶屋が製作すると入荷できます":"発注時に家計から支払います",x,bottom,w-158,40,14,Mint);
            Tag("行動に戻る",x+w-136,bottom,136,40,Button.Act,p.id);
        }
    }
}
