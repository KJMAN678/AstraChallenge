using System;
using System.Collections.Generic;
using Lune.Art;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        int edge;
        float pageX,pageY,pageW,pageH;
        int countRows;
        readonly List<int> rowIds=new List<int>();
        readonly List<int> residents=new List<int>();
        static readonly string[] sceneTitles={"鐘の広場","店主の外出","足りない旅費","最後の一本","十五人の暮らし","月白の地下回廊","リュネ王国","黒曜の継承戦","王都と五つの町","星渡りの大陸","小さな手","教会の灯","噴水前の三つの輪","大剣の稽古","王女と軍議卓","黒曜城の初鳴き","王家を継ぐ子"};
        static readonly string[] sceneSub={
            "戦士と、噴水のそばの旧友。","武具店のリラはまだ白鹿亭の中。","手元は35G。あと45G足りない。","欲しかった剣が売り切れていた。",
            "町の十五人と、二つの城の一日。","地下書庫から吊り橋を渡り、宝物庫へ。","75の命と、黒曜城から迫る魔王軍。","狼と魔法使いが次の王位を争う。",
            "400の命。各地の市をつなぐ交易路。","1,200の命。16の町に広がる暮らし。",
            "鍛冶屋の家に新しい命。兄になったルカ。","蘇生まであと21G。レオンはどうする？",
            "ロッコの曲芸に、ルカが目を輝かせる。","訓練人形を前に、レオンが大剣を振る。",
            "父王と並び、近衛隊長の報告を聞く。","テイマーが見守る巣で、竜の卵が揺れた。",
            "老王の養子が成人するまでの一分間。"};
        void Panel(float dt)
        {
            bool inside=mx>=0 && my>=0 && mx<W && my<H;
            bool at=inside && (mx<8||mx>=W-8||my<8||my>=H-8);
            if(!MenuVisible && !dragging && !down)
            {
                atEdge=at?atEdge+dt:0;
                if(!panel && atEdge>=.25f)
                {
                    edge=my<8?0:my>=H-8?1:mx<8?2:3;
                    panel=true;leavePanel=0;
                }
            }
            if(!panel)return;
            bool side=edge>=2;
            float w=side?206:Math.Min(1000,W-26),h=side?Math.Min(H-30,470):76;
            float x=side?(edge==2?12:W-w-12):(W-w)/2;
            float y=side?(H-h)/2:(edge==0?13:H-h-13);
            bool between=side?((edge==2?mx<x+w+12:mx>x-12) && inside):
                                     ((edge==0?my<y+h+12:my>y-12) && inside);
            if(!MenuVisible)
            {
                leavePanel=between||at||Over(x,y,w,h)?0:leavePanel+dt;
                if(leavePanel>.31f){panel=false;return;}
            }
            if(page!=Page.None)return;
            Card(x,y,w,h);
            string weather=World.SkyName;
            string date=World.Date;
            float unit=(w-30)/12f;
            Icon(Mark.Sun,x+31,y+37,Gold,11);
            Text(date,x+54,y+13,side?145:unit*2.6f,26,side?14:16,Paper,0,1);
            Text(weather+"   /   "+(clock.Rate==0?"一時停止":clock.Rate+"倍速"),x+54,y+37,148,23,13,Gold);
            float sx=side?x+13:x+3.25f*unit,sy=side?y+78:y+18;
            float sw=side?36:Math.Min(48,unit*.64f);
            if(!side)Line(sx-15,y+17,sx-15,y+h-17,Smoke);
            foreach(int speed in Playback.Speeds)
            {
                bool active=speed==clock.Rate;
                bool hover=Area(sx,sy,sw-3,40,Button.Speed,speed);
                int fg=active?Ink:Paper;
                Rect(sx,sy,sw-3,40,active?Gold:hover?Smoke:Night,7);
                if(speed==0)
                {
                    float c=sx+(sw-3)*.5f;
                    Rect(c-5,sy+13,3.5f,14,fg,1.5f);Rect(c+1.5f,sy+13,3.5f,14,fg,1.5f);
                }
                else Text(speed+"×",sx,sy,sw-3,40,sw<37?12:14,fg,1,1);
                sx+=sw;
            }
            if(!side)Line(sx+10,y+17,sx+10,y+h-17,Smoke);
            float bx=side?x+15:sx+23,by=side?y+132:y+18;
            int tools=(Saves==null?8:9)+(Music.Enabled?1:0);
            float bw=side?w-30:(x+w-12-bx)/(tools+.75f),bh=side?Math.Min(47,(h-140)/tools):40;
            void Tool(string label,Button cmd)
            {
                bool hot=Area(bx,by,bw-2,bh,cmd);
                if(hot)Rect(bx,by,bw-2,bh,Smoke,6);
                Text(label,bx,by,bw-2,bh,bw>=76?15:13,hot?Gold:Paper,1,1);
                if(side)by+=bh;else bx+=bw;
            }
            Tool("広場",Button.Centre);Tool("地図",Button.Atlas);
            float roofWidth=side?bw:bw*1.75f;
            RoofButton(bx,by,roofWidth-2,bh,side);
            if(side)by+=bh;else bx+=roofWidth;
            Tool("住人",Button.Residents);Tool("年表",Button.Records);Tool("物語",Button.Scenes);
            if(Saves!=null)Tool("保存",Button.Settings);
            Tool("AI",Button.Decision);
            if(Music.Enabled)Tool("音楽",Button.Sound);
            Tool("操作",Button.Guide);
        }

        void Sheet(string title,string subtitle,float width,float height,Mark icon=Mark.Book,bool? attackSide=null)
        {
            float w=pageW=Math.Min(W-34,width),h=pageH=Math.Min(H-28,height);
            float x=pageX=(W-w)/2,y=pageY=(H-h)/2;
            Rect(0,0,W,H,Night,0,.28f);
            Card(x,y,w,h);
            Icon(icon,x+35,y+35,Gold,12);
            Text(title,x+60,y+17,w-(attackSide.HasValue?410:130),34,23,Paper,0,2);
            if(attackSide.HasValue)subtitle=AttackSwitch(attackSide.Value,x+w-237,y+15,subtitle);
            Text(subtitle,x+27,y+55,w-58,24,14,Pale);
            bool hover=Area(x+w-56,y+13,42,42,Button.Close);
            Dot(x+w-35,y+34,16,hover?Smoke:Night);
            Icon(Mark.Plus,x+w-35,y+34,Paper,10);
            Line(x+26,y+90,x+w-26,y+90,Smoke);
        }
        void ScenePicker()
        {
            int count=ScenarioCount;
            Sheet("物語を始める","M で両城を訪ねられます。自動攻撃の初期設定は、開始後も王家（R）と魔王軍（K）で変更できます。",845,693,Mark.Leaf);
            Tag("異変を試す   E",pageX+pageW-229,pageY+16,159,35,Button.Trials,0,false,14);
            int rows=(count+1)/2;
            float w=(pageW-60)*.5f,step=(pageH-118)/rows;
            for(int i=0;i<count;i++)
            {
                int col=i<10?i/5:i%2,row=i<10?i%5:i/2;
                bool last=i==count-1 && count%2==1;
                float x=pageX+24+(last?(w+12)*.5f:col*(w+12)),y=pageY+103+row*step;
                bool hover=Area(x,y,w,step-7,Button.New,i);
                bool current=World.Data.scene==(Scenario)i;
                Rect(x,y,w,step-7,hover?Smoke:current?Jade:Night,8);
                Text((i+1).ToString("00"),x+7,y,43,step-7,17,Gold,1,2);
                Text(sceneTitles[i],x+59,y+4,w-194,step*.46f,17,Paper,0,1);
                bool attack=Lune.World.DefaultAutoAttack((Scenario)i);
                Text(attack?"自動攻撃 ON":"自動攻撃 OFF",x+w-134,y+4,94,step*.46f,12,attack?Gold:Mint,2,1);
                Text(sceneSub[i],x+59,y+step*.45f,w-72,step*.39f,13,Pale);
                Icon(Mark.Diamond,x+w-24,y+step*.27f,hover||current?Gold:Faint,7);
            }
        }
        static int ScenarioCount=>sceneTitles.Length;
        void DreamPicker()
        {
            var p=SelectedPerson;
            if(p==null){Close();return;}
            Sheet("夢を託す",p.name+"の今の夢は「"+Terms.Goals[(int)p.dream]+"」。",544,378,Mark.Leaf);
            float w=(pageW-64)*.5f,x=pageX+26,y=pageY+112;
            int n=0;
            for(int i=0;i<Terms.Goals.Length;i++)
            {
                if(!World.CanDream(p,(Dream)i))continue;
                float bx=x+(w+12)*(n%2),by=y+56*(n/2);n++;
                if((Dream)i!=p.dream)Tag(Terms.Goals[i],bx,by,w,45,Button.Choose,i);
                else
                {
                    Rect(bx,by,w,45,Night,7);Text(Terms.Goals[i],bx,by,w,45,15,Gold,1,1);
                }
            }
            Text("人生の転機には、本人が夢を見直すことがあります。",x,pageY+pageH-52,pageW-52,32,13,Pale);
        }
        void Guide()
        {
            Sheet("鐘の町リュネ","時の流れに任せて、気になる誰かの一日を追ってみましょう。",627,588,Mark.Sun);
            float x=pageX+29,y=pageY+101,h=(pageH-178)/((World.IsRealm?14:12)+(World.Towns.Count>1?1:0)+(Music.Enabled?1:0));
            void Row(string left,string right)
            {
                Text(left,x,y,185,h,14,Gold,0,1);Text(right,x+190,y,pageW-246,h,14);
                y+=h;
            }
            Row("画面端に少し留まる","日時、速度、住人、年表を開く");
            Row("右クリック / Control＋左","憑依、夢、人物詳細、人生記録、お気に入り");
            Row("左ドラッグ / ホイール","カメラを動かす / 拡大・縮小。最も引くと全景");
            Row("左クリック","憑依していないときは、人物を選んで気持ちを見る");
            Row("憑依中の左クリック","地面は移動、人・建物・道具は指示を選択。本人は行動一覧");
            Row("Esc","メニューを閉じる / 憑依を解除する");
            Row("Space / 1・2・5・X","一時停止・再開 / 1・2・5・10倍速");
            Row("C / F / P","広場 / 憑依・本人に戻る / 住人を探す");
            Row("O（英字） / 屋根","町・王城・魔王城の屋根と手前の壁を一括で切り替える");
            Row("M / I / G / A / L","地図 / 人物詳細 / 家計 / 憑依中の行動 / ローカルAI");
            if(World.Towns.Count>1)Row("B","広域図で町の移動・交易の記録を確認");
            if(World.IsRealm)
            {
                Row("R / K / T","王家 / 魔王軍 / テイマー　各陣営で自動攻撃を切替");
                Row("国王・魔王に憑依中","軍議卓をクリック、または M で自軍の軍議卓を選ぶ");
            }
            if(Music.Enabled)Row("V / U","音楽・試聴 / 消音・解除");
            Row("E","異変を試す / 試遊を終えて元の世界に戻る");
            Row("J / N / S / H","年表 / 新しい物語 / 保存・再開 / この手引き");
            Tag("町に戻る",x,pageY+pageH-62,pageW-58,40,Button.Close,0,true);
        }

        void Navigation(int total,int rows,string note="")
        {
            float x=pageX+26,y=pageY+pageH-60;
            Text(note!=""?note:total==0?"まだ記録はありません":$"{offset+1} – {Math.Min(total,offset+rows)}   /   {total}",x,y,pageW-220,36,14,Pale);
            if(offset>0)Tag("前へ",pageX+pageW-183,y,73,36,Button.Prev,rows);
            if(offset+rows<total)Tag("次へ",pageX+pageW-101,y,73,36,Button.Next,rows);
        }

        void Census()
        {
            residents.Clear();
            foreach(var p in World.Data.people)if(p.favorite && InCensus(p))residents.Add(p.id);
            foreach(var p in World.Data.people)if(!p.favorite && InCensus(p))residents.Add(p.id);
            Sheet(World.Towns.Count>1?World.RegionName+" の住人":"住人名簿","お気に入りは先頭に表示されます。名前を選ぶと人生記録へ。",711,607,Mark.Star);
            int rows=Math.Max(1,(int)((pageH-224)/47));
            offset=Math.Clamp(offset,0,Math.Max(0,residents.Count-1));
            float x=pageX+23,w=pageW-46;
            float tab=w/censusTabs.Length;
            for(int t=0;t<censusTabs.Length;t++)
                Tag(censusTabs[t],x+t*tab,pageY+100,tab-4,35,Button.Filter,t,censusFilter==t,13);
            for(int n=0;n<rows && n+offset<residents.Count;n++)
            {
                Person p=Get(residents[n+offset]);
                float y=pageY+144+n*47;
                if(Area(x,y,w-106,43,Button.Inspect,p.id))Rect(x,y,w-106,43,Jade,6);
                if(p.favorite)Icon(Mark.Star,x+16,y+21,Gold,8);
                Text(p.name,x+36,y,157,43,16,Paper,0,1);Text(World.Title(p) is string rank && rank!=""?rank:p.JobName,x+192,y,119,43,14,Pale);
                Text(p.Alive?p.age+"歳":"故人",x+298,y,70,43,14,Pale);
                Text(!p.Alive?RescuePlace(p):p.army?"魔王軍":World.LocalArea(p.pos),x+376,y,159,43,13,p.army?Gold:Pale);
                if(CanSee(p))Tag("憑依",x+w-105,y+3,100,37,Button.Find,p.id);
                else if(World.RescuePending(p))Tag("救助状況",x+w-105,y+3,100,37,Button.Chapel,p.id,true);
            }
            Navigation(residents.Count,rows);
        }
        void Register(bool personal)
        {
            Person p=personal?SelectedPerson:null;
            var shop=World.Data.shop;
            string status=World.Date+"     "+World.SkyName;
            Sheet(p==null?(World.Towns.Count==1?"世界年表":World.RegionName+" の近況"):p.name+" の人生",p==null?status:
                $"{Terms.Peoples[(int)p.species]}　{p.age}歳　{p.JobName}  Lv.{p.Level}　　世帯の所持金  {World.Wallet(p).gold}G",695,591);
            float x=pageX+25,w=pageW-50,y=pageY+102;
            if(p!=null)
            {
                if(p.act==Intent.Abroad)Text("ノルド公国に帰還",x+3,y,w-324,48,15,Mint,0,1);
                else if(!p.Alive)Memorial(p,x+3,y,w-324);
                else
                {
                    Text("夢　"+Terms.Goals[(int)p.dream],x+3,y,w-324,28,15,Gold,0,1);
                    Text("装備　"+EquipmentLabel(p),x+3,y+30,w-324,24,14,Pale);
                }
                Tag("家系図",x+w-313,y+6,85,39,Button.Family,p.id);
                Tag("人物詳細",x+w-218,y+6,96,39,Button.Details,p.id);
                if(CanSee(p))Tag("憑依",x+w-110,y+6,110,39,Button.Find,p.id,true);
                else if(World.RescuePending(p))Tag("救助状況",x+w-110,y+6,110,39,Button.Chapel,p.id,true);
            }
            else
            {
                Text(World.Destroyed(shop.building)?"武具店　再建中":shop.owner>=0?Get(shop.owner).name+"の武具店　"+(World.Open?"営業中":"留守"):"武具店　空き店舗",x+3,y,w-160,28,15,Gold,0,1);
                Text($"鉄の剣   {shop.price}G　　在庫 {shop.swords}本　　売上 {shop.revenue}G",x+3,y+30,w-142,24,14,Pale);
                Tag("年・分野で探す",x+w-248,y+6,126,39,Button.Almanac,0,true);
                Tag("住人名簿",x+w-110,y+6,110,39,Button.Residents);
            }
            y+=65;
            Line(x,y,x+w,y,Smoke);y+=9;
            var list=World.Data.journal;
            IndexJournal(p);
            countRows=Math.Max(1,(int)((pageH-242)/48));
            if(anchorEntry>0 && anchorEntry<=list.Count)
            {
                int i=rowIds.BinarySearch(anchorEntry-1);
                if(i>=0)offset=Math.Clamp(rowIds.Count-1-i-countRows/2,0,Math.Max(0,rowIds.Count-countRows));
            }
            offset=Math.Clamp(offset,0,Math.Max(0,rowIds.Count-1));
            for(int n=0;n<countRows && offset+n<rowIds.Count;n++)
            {
                var e=list[rowIds[rowIds.Count-1-n-offset]];
                bool over=Area(x,y,w,44,Button.WorldEvent,e.id);
                if(over || e.id==anchorEntry)Rect(x,y,w,44,over?Smoke:Jade,6);
                if(e.id==anchorEntry)Rect(x,y+3,3,38,Gold,1);
                Text(Terms.Stamp(e.time),x+8,y,145,44,13,Mint);
                if(e.happening!=EventKind.None)
                {
                    EventSeal(e.happening,x+172,y+22,15);
                    Text(e.line,x+196,y,w-203,44,14,EventTint(e.happening));
                }
                else Text(e.line,x+159,y,w-166,44,14,Paper);
                y+=48;
            }
            Navigation(rowIds.Count,countRows);
            if(p!=null)
            {
                Tag("世界年表",x+140,pageY+pageH-60,96,36,Button.Records);
                Tag("思い出",x+244,pageY+pageH-60,96,36,Button.Memories,p.id);
            }
        }
        partial void Layout(float dt,int width,int height)
        {
            W=Math.Max(1,width);H=Math.Max(1,height);
            hits.Clear();StoreIfNeeded(dt);
            if(Get(follow) is Person past && !past.Alive && !World.RescuePending(past))follow=-1;
            Person tracked=Get(follow);
            if(tracked!=null)
            {
                V target=FollowPoint(tracked);
                float s=dt==0?1:1-(float)Math.Exp(-dt*(9+clock.Rate*2));
                if(watchChase!=null)target=FramePursuit(target,s);
                target=Camera.TrackingTarget(target);
                Camera.focus=V.Lerp(Camera.focus,target,s);
                if(V.Distance(Camera.focus,target)>Camera.height*3)Camera.focus=target;
            }
            else watchChase=null;
            look=tracked==null?(Spot?)null:World.RescuePending(tracked)?RescueCart.Position(World,tracked):town.layout.At(tracked);
            // At the chapel the party and litter should remain in sight even after a drag.
            var porch=Town.At(Place.Church);
            if(!look.HasValue && Camera.height<=8 && new Spot(Camera.focus.X,Camera.focus.Z).Distance(porch)<2.7f)
                look=porch+new Spot(-.24f,-.71f);
            // Clear nearby foliage around the two far posts and the rack.
            if(!look.HasValue && Camera.height<=9 && new Spot(Camera.focus.X,Camera.focus.Z).Distance(YardFocus)<1.91f)
                look=Town.StrawPost(2)-new Spot(.64f,.56f);
            if(SelectedPerson!=null && SelectedPerson.thoughtAt>seenThought &&
                SelectedPerson.thoughtAt>=World.Now-World.Hz*3 &&
                (bubbleTime<=0 || bubbleTime<1.7f))Say(SelectedPerson);
            softer(dt,ref bubbleTime);
            if(Music.Enabled)
            {
                Music.Update(ViewMusic(),dt);
                if(page==Page.Music)songTime+=dt;
            }
            DrawPin(dt);
            OmenSymbols();
            ConversationBubbles();
            if(page==Page.None){Speech();DrawOrders();TableHint();}
            Panel(dt);
            TrialBar();
            Notify(dt);
            switch(page)
            {
                case Page.Trials:TrialPicker();break;
                case Page.Ring:Ring();break;
                case Page.Target:TargetMenu();break;
                case Page.Guide:Guide();break;
                case Page.Preferences:SaveMenu();break;
                case Page.Music:MusicPage();break;
                case Page.Confirm:Confirm();break;
                case Page.Scenes:ScenePicker();break;
                case Page.Royal:RoyalHouse();break;
                case Page.Strategy:CommandMap();break;
                case Page.Provinces:Provinces();break;
                case Page.Freight:Freight();break;
                case Page.Dreams:Intelligence();break;
                case Page.Events:EventPage();break;
                case Page.Relations:Memories();break;
                case Page.Register:Register(false);break;
                case Page.Chapel:ChapelPage();break;
                case Page.Almanac:Almanac();break;
                case Page.YearRegions:YearRegions();break;
                case Page.Residents:Census();break;
                case Page.Goals:DreamPicker();break;
                case Page.Person:Register(true);break;
                default:MorePages();break;
            }
        }
        partial void MorePages();
    }
}
