using System;

namespace Lune.Play
{
    public sealed partial class Game
    {
        void Freight()
        {
            if(World.Towns.Count<2){Show(Page.Map);return;}
            orders.Clear();int sent=0;
            foreach(var t in World.Towns)
            {
                sent+=t.Data.intercityOrders;
                foreach(var f in t.Data.freight)orders.Add((t.Region,f));
            }
            orders.Sort((a,b)=>{
                int cmp=b.load.ordered.CompareTo(a.load.ordered);
                if(cmp==0)cmp=a.region.CompareTo(b.region);
                if(cmp==0)cmp=a.load.building.CompareTo(b.load.building);
                if(cmp==0)cmp=a.load.product.CompareTo(b.load.product);
                return cmp;
            });
            Sheet("町から町への交易",$"累計 {sent:N0} 件　　各町の直近24件を表示します。町の名前を選ぶと取引した店主を追えます。",842,600,Mark.Book);
            float x=pageX+24,y=pageY+101,w=pageW-48;
            float col=w*.232f,goods=w*.195f,when=w-2*col-goods;
            Text("発送元",x+11,y,col,24,13,Gold);
            Text("届け先",x+col+11,y,col,24,13,Gold);
            Text("品物　／　取引額",x+2*col+7,y,goods,24,13,Gold);
            Text("状況　／　到着日時",x+2*col+goods,y,when,24,13,Gold);
            y+=29;
            offset=Math.Clamp(offset,0,Math.Max(0,orders.Count-1));
            int rows=(int)((pageH-211)/55f);
            for(int k=0;k<rows && k+offset<orders.Count;k++)
            {
                int i=k+offset;
                var row=orders[i];var f=row.load;
                Tag(World.Towns[f.source].RegionName,x,y+4,col-8,43,Button.Trader,i*2,false,13);
                Tag(World.Towns[row.region].RegionName,x+col,y+4,col-8,43,Button.Trader,i*2+1,false,13);
                Text(Settings.Goods[(int)f.product]+" × "+f.units,x+col*2+7,y+2,goods-8,24,14,Paper,0,1);
                Text(f.value+" G",x+col*2+7,y+24,goods-8,24,13,Pale);
                float p=x+col*2+goods;
                bool pending=World.Now<f.due;
                Text(pending?"輸送中":"配達済み",p,y+2,when,24,14,pending?Gold:Mint,0,1);
                Text(Terms.Stamp(f.due),p,y+25,when,23,13,Pale);
                y+=55;
            }
            if(orders.Count==0)Text("まだ町の間で注文がありません",x,y,w,72,15,Pale,1);
            Navigation(orders.Count,rows,$"直近 {orders.Count:N0}件　／　{offset/rows+1}頁");
            Tag("広域図に戻る",x+w-350,pageY+pageH-60,151,36,Button.Provinces);
        }
    }
}
