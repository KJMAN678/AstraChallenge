using System;
using System.Collections.Generic;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static readonly string[] Needs={"空腹","眠気","退屈","交流","清潔","排泄","愛情"};
        static string EquipmentLabel(Person p,bool showStored=false)
        {
            string weapon=Town.Practising(p)>=0?"大剣（稽古場の備品）":
                p.equipped?p.BladeName:showStored && p.hasSword?p.BladeName+"（未装備）":"";
            if(p.hasArmour)return weapon==""?p.PlateName:weapon+"・"+p.PlateName;
            return weapon==""?"なし":weapon;
        }
        void Details()
        {
            var p=SelectedPerson;if(p==null){Close();return;}
            var pot=World.Wallet(p);
            string mark=p.Sick?p.tended?(p.herb?"薬草と看病で療養中":"看病で療養中"):p.herb?"薬草で療養中":"灰の熱":
                p.foreigner?"ノルド公国軍":p.legend!=LegendOrigin.None?World.Origins[(int)p.legend]:
                World.Crimson && p.species==Species.Demon?"赤い月　魔力×2":"";
            Sheet(p.name+"　"+p.JobName+(mark==""?"":"　／　"+mark),
                $"{p.age}歳　{Terms.Peoples[(int)p.species]}　{p.Traits}　　{Settings.Moods[(int)p.feeling]}",742,586,Mark.Diamond);
            float x=pageX+28,w=pageW-56,y=pageY+97;
            float step=Math.Min(31,(pageH-212)/12);
            float h=y+step;
            int field=p.inside>=0?p.inside:Town.NearestHouse(p.pos);
            string location=field>=0 && field<World.BuildingCount?World.BuildingName(field):World.LocalArea(p.pos);
            string doing=Settings.Activity(p.act==Intent.Travel?p.plan:p.act);
            if(Town.Practising(p)>=0){location="稽古場";doing="大剣の稽古";}
            string activity=p.act==Intent.Travel?doing+"に向かう":doing;
            Text(location+"   /   "+activity,x,y,w*.59f,step,15,Gold,0,1);
            Text("夢　"+Terms.Goals[(int)p.dream],x+w*.56f,y,w*.44f,step,15,Gold,2);
            y+=step*1.29f;
            float col=w*.305f;
            for(int j=0;j<16;j++)
            {
                float left=x+(j%2)*col,top=y+step*(j/2);
                string value=j==0?p.hp+" / "+p.maxHP:j==1?p.mp+" / "+p.maxMP:p.traits[j].ToString();
                Rect(left,top,col-8,step-3,Night,4,.61f);
                Text(Settings.Attributes[j],left+11,top,96,step-3,13,Pale);
                Text(value,left+84,top,col-106,step-3,14,Paper,2,1);
            }
            float nx=x+.636f*w,width=w*.364f;
            Text("今の欲求",nx,y,width,step,14,Gold,0,1);
            for(int j=0;j<7;j++)
            {
                float value=j switch{0=>p.hunger,1=>p.tired,2=>p.bored,3=>p.lonely,4=>p.dirty,5=>p.bladder,_=>p.homesick};
                float top=y+step*(j+1);
                Text(Needs[j],nx,top,76,step-3,14,Pale);
                Rect(nx+58,top+step*.5f-5,width-62,7,Night,4);
                if(value>.01f)Rect(nx+58,top+step*.5f-5,Math.Min(1,value)*(width-62),7,value>.79f?0xe4865e:Mint,4);
            }
            y+=step*8.3f;
            Line(x,y,x+w,y,Smoke);
            string equipment=EquipmentLabel(p,true);
            string skills="";
            for(int i=0;i<Settings.SkillNames.Length;i++)
                if(World.CanUse(p,(Skill)i))skills+=(skills.Length==0?"":"・")+Settings.SkillNames[i];
            Text($"装備　{equipment}　　携帯食 {p.food}　　薬草 {p.remedies}",x,y+4,w*.68f,step,14,Paper);
            if(!p.IsCreature)Tag("家計　"+pot.gold+"G　›",x+w*.71f,y+3,w*.29f,step,Button.Accounts,p.id,false,14);
            Text("技　"+(skills==""?"なし":skills),x,y+step+4,w*.58f,step,14,Pale);
            string house=World.Address(pot);
            Text("住まい　"+house,x+w*.51f,y+step+4,w*.49f,step,14,Pale,2);
            y=pageY+pageH-67;
            float wide=w/5;
            Tag("人生記録",x,y,wide-7,40,Button.Inspect,p.id);
            Tag("家系図",x+wide,y,wide-7,40,Button.Family,p.id);
            if(p.Alive)
            {
                if(p.Adult && !p.IsCreature && !p.foreigner)Tag("職歴・転職",x+wide*2,y,wide-7,40,Button.JobMenu,p.id);
                Tag("夢を託す",x+wide*3,y,wide-7,40,Button.Give);
                Tag("憑依",x+wide*4,y,wide,40,Button.Find,p.id,true);
            }
        }
        void Jobs()
        {
            Person p=SelectedPerson;
            if(p==null){Close();return;}
            Sheet(p.name+" の職歴","希望する職業を選ぶと訓練を始めます。条件を満たすまでは今の職業を続けます。",696,581,Mark.Leaf);
            int jobs=p.legend==LegendOrigin.None?8:Terms.Jobs.Length;
            float x=pageX+25,w=pageW-50,top=pageY+102,h=(pageH-180)/jobs;
            for(int i=0;i<jobs;i++)
            {
                float y=top+i*h;var job=(Profession)i;bool current=p.job==job&&!p.apprentice;
                Rect(x,y,w,h-4,current?Jade:Night,7,.89f);
                Text(Terms.Jobs[i],x+12,y,110,h-4,15,current?Gold:Paper,0,1);
                Text(p.levels[i]>0?"Lv."+p.levels[i]:"未経験",x+128,y,65,h-4,13,Pale);
                Text(World.Requirement(job),x+192,y,w-310,h-4,13,Pale);
                if(current ||p.wantsJob&&p.aspiring==job)
                    Text(current?"本職":"希望中",x+w-116,y,113,h-4,14,Gold,1,1);
                else if(job==Profession.Tamer && !p.army)
                    Text("入隊が必要",x+w-116,y,113,h-4,13,Pale,1);
                else Tag("希望する",x+w-111,y+4,104,h-12,Button.Training,i);
            }
            Tag("人物詳細に戻る",x,pageY+pageH-62,171,39,Button.Details,p.id);
            if(World.CanEnlist(p))Tag("魔王軍に志願",x+w-162,pageY+pageH-62,162,39,Button.Volunteer,p.id);
            else if(World.IsKeeper(p)&&World.IsRealm)Tag("相棒の世話",x+w-162,pageY+pageH-62,162,39,Button.Keepers,p.id);
            else if(World.IsRealm&&p.army)Tag("魔王軍",x+w-162,pageY+pageH-62,162,39,Button.Court);
        }
        void Instructions()
        {
            var p=SelectedPerson;
            if(!World.Possessing(p)){Close();return;}
            if(p.battle>=0){Close();return;}
            bool merchant=World.OwnStore(p)!=null,smith=World.CanDevelop(p);
            Sheet(p.name+" に憑依中","地面で移動、人や物で行動を選べます。M で周辺図、F で本人の位置へ。",612,merchant || smith?461:408,Mark.Hand);
            float x=pageX+25,y=pageY+105,width=(pageW-62)/2;
            int n=0;
            void Choice(string label,Intent intent)
            {
                Tag(label,x+(width+12)*(n%2),y+53*(n/2),width,43,Button.Instruct,(int)intent);
                n++;
            }
            if(p.party<0)
            {
                Choice("食事をする",Intent.Eat);Choice("眠る",Intent.Sleep);
                Choice("誰かに会う",Intent.Social);Choice(p.IsCreature?"すみかへ戻る":"広場で遊ぶ",Intent.Play);
                if(!p.IsCreature)
                {
                    Choice("入浴する",Intent.Bath);Choice("お手洗い",Intent.Toilet);
                    if(p.CanWork)Choice("本職の仕事をする",Intent.Work);
                    if(smith)Tag("装備の開発",x,y+212,pageW-50,43,Button.Workshop,p.id,true);
                    if(merchant)Tag("商品の仕入れ",x,y+212,pageW-50,43,Button.Stockroom,p.id,true);
                    if(!p.Infant)Tag("買い物に行く",x+(width+12)*(n%2),y+53*(n/2),width,43,Button.Market,p.id);
                }
            }
            else Text("仲間と一緒に旅を続けています。戦闘中は戦い方を指示できます。",x,y,pageW-54,61);
            Tag("人物詳細",x,pageY+pageH-70,width,44,Button.Details,p.id);
            Tag("憑依を解除",x+width+12,pageY+pageH-70,width,44,Button.Control,p.id,true);
        }
        partial void MorePages()
        {
            switch(page)
            {
                case Page.Details:Details();break;
                case Page.Purse:Accounts();break;
                case Page.Market:Shopping();break;
                case Page.Workshop:Workshop();break;
                case Page.Stockroom:Stockroom();break;
                case Page.Jobs:Jobs();break;
                case Page.Actions:Instructions();break;
                case Page.Map:Atlas();break;
                case Page.Household:FamilyPage();break;
                case Page.Army:Court();break;
                case Page.Tamer:Keepers();break;
                case Page.Volunteer:Volunteer();break;
                default:ExtraPages();break;
            }
        }
        partial void ExtraPages();
        partial void ExtraClick(Button command,int id);
        partial void MoreButtons(Button button,int value)
        {
            var p=SelectedPerson;
            switch(button)
            {
                case Button.Details:Select(value);Show(Page.Details);break;
                case Button.Accounts:Select(value);Show(Page.Purse);break;
                case Button.Market:OpenMarket(value);break;
                case Button.MarketClass:specialMarket=!specialMarket;break;
                case Button.Workshop:Show(Page.Workshop);break;
                case Button.Design:
                    if(World.DirectDesign((TradeGood)value)){Close();Message(Settings.Goods[value]+"の製作を指示しました");}
                    else Message("材料費と現在の作業を確認してください");
                    break;
                case Button.Stockroom:case Button.StockGood:case Button.StockCount:case Button.StockOrder:case Button.StockClass:
                    StockClick(button,value);break;
                case Button.Purchase:
                    if(World.DirectBuy((TradeGood)value,marketSite))Focus(World.Data.controlled);
                    else {Close();Message("在庫や手持ちのお金が変わり、購入できませんでした");}
                    break;
                case Button.Family:Select(value);Show(Page.Household);break;
                case Button.JobMenu:Select(value);Show(Page.Jobs);break;
                case Button.Training:
                    World.RequestTraining(p,(Profession)value);
                    if(World.Possessing(p))World.DirectAction(Intent.Change);
                    Message(p.name+"が"+Terms.Jobs[value]+"を目指します");Close();break;
                case Button.Act:Select(value);Show(Page.Actions);break;
                case Button.Atlas:Show(Page.Map);break;
                case Button.Visit:ChooseLocation(value);break;
                case Button.Court:case Button.Keepers:case Button.Volunteer:case Button.JoinArmy:
                case Button.Befriend:case Button.Assign:case Button.OpenDuel:CourtClick(button,value);break;
                case Button.Instruct:
                    if(!World.DirectAction((Intent)value))Message("今はできない行動です");
                    Close();break;
                default:ExtraClick(button,value);break;
            }
        }
    }
}
