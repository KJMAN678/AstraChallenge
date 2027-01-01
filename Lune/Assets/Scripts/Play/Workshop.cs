using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        void Workshop()
        {
            var p=SelectedPerson;
            if(!World.CanDevelop(p) || !World.Possessing(p)){Close();return;}
            var book=p.smithy;
            int cash=World.Wallet(p).gold;
            Sheet(p.name+"の工房　Lv."+p.Level+"　／　家計 "+cash+" G",
                "初めての品は試作を重ねて開発します。完成品は町の武具店が買い付けます。",774,480,Mark.Diamond);
            float x=pageX+27,w=pageW-54,y=pageY+102,h=(pageH-210)/4;
            void Column(string label,float left,float width)=>Text(label,x+w*left,y,w*width,25,13,Gold,0,1);
            Column("設計",.018f,.24f);Column("効果",.26f,.13f);Column("材料費",.4f,.18f);
            Column("工程",.58f,.1f);Column("在庫",.69f,.1f);
            y+=27;
            for(int i=Equipment.BasicGoods;i<Settings.Goods.Length;i++)
            {
                var item=(TradeGood)i;
                bool current=book?.project==item,known=book?.Learned(item)==true;
                int level=Equipment.Level(item),steps=known?1:1+Equipment.Tier(item);
                int done=current?book.progress:0,material=Equipment.Material(item);
                Rect(x,y,w,h-5,current?Jade:Night,7);
                Text(Settings.Goods[i],x+w*.018f,y+2,w*.236f,h*.5f,16,Paper,0,1);
                Text(known?"開発済み":current?"試作中":"Lv."+level+" から",x+w*.018f,y+h*.41f,w*.23f,h*.46f,13,known?Mint:Pale);
                Text(Equipment.Effect(item),x+w*.26f,y,w*.135f,h-5,14,Mint);
                Text(material+" G × "+(steps-done),x+w*.4f,y,w*.17f,h-5,15,Gold);
                Text(done+" / "+steps,x+w*.58f,y,w*.11f,h-5,15);
                Text(p.Finished(item)+" 点",x+w*.69f,y,w*.1f,h-5,15);
                string why=p.Level<level?"Lv.不足":book!=null && book.project!=0 && !current?"他を製作中":
                    current && (p.act==Intent.Forge || p.act==Intent.Travel && p.plan==Intent.Forge)?"製作中":
                    p.Finished(item)>=99?"在庫上限":cash<material?"資金不足":"";
                if(why=="")Tag(known?"製作する":current?"再開する":"開発する",x+w*.806f,y+5,w*.18f,h-15,Button.Design,i,true);
                else Text(why,x+w*.806f,y,w*.18f,h-5,14,Pale,1);
                y+=h;
            }
            Text("材料費は各工程の完了時に支払います。開発後は1工程で製作できます。",x,pageY+pageH-63,w-145,40,13,Pale);
            Tag("行動に戻る",x+w-136,pageY+pageH-63,136,40,Button.Act,p.id);
        }
    }
}
