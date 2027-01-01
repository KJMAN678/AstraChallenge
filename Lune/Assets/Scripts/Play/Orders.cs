namespace Lune.Play
{
    public sealed partial class Game
    {
        void DrawOrders()
        {
            var p=Get(World.Data.controlled);
            if(p==null || p.act!=Intent.Battle || !p.CanFight)return;
            float w=566,x=(W-w)/2f,y=H-96;
            if(panel && edge==1)y-=96;
            if(InTrial && !panel)y-=58;
            if(Get(p.orderTarget) is Person target)
            {
                Rect(x+14,y-34,224,33,Night,6,.92f);
                Text((p.order==Order.Defend?"護衛　":"優先攻撃　")+target.name,x+27,y-34,201,33,14,Gold);
            }
            Card(x,y,w,70);
            Text(p.name,x+20,y+10,128,29,17,Gold,0,1);
            Text("HP   "+p.hp+" / "+p.maxHP,x+20,y+36,125,25,14,Pale);
            Tag("おまかせ",x+138,y+15,92,40,Button.Tactic,0,p.order==Order.Auto);
            Tag("攻撃優先",x+237,y+15,95,40,Button.Tactic,1,p.order==Order.Attack);
            Tag("仲間を守る",x+339,y+15,110,40,Button.Tactic,2,p.order==Order.Defend);
            Tag("逃げる",x+456,y+15,93,40,Button.Tactic,3,p.order==Order.Retreat);
        }
    }
}
