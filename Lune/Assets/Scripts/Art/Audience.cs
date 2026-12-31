using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        bool Fans(World w,Person p,float fraction,float dt)
        {
            var bard=w.PersonAt(p.companion);
            if(bard==null || bard.act!=Intent.Perform || !bard.Alive || p.inside>=0 || p.Walking ||
                p.Ground.Distance(bard.Ground)>4.6f)return false;
            float t=(w.Now-bard.begun+fraction)/World.Hz;
            float duration=(bard.next-bard.begun)/(float)World.Hz;
            float phase=p.id*2.71f;
            float look=Window(t-Cascade.HighThrow(duration),-.47f,.6f,.78f,1.50f);
            float end=duration-2.91f+.079f*(p.id%4);
            float clap=Window(t,end-.08f,end+.4f,end+1.96f,end+2.49f);
            float beat=Cos((t-end)*Tau*(p.Child?3.6f:2.68f)+phase);
            float lean=Sin(t*1.32f+phase);
            TurnTo(p.heading,dt);
            walk=sit=interact=salutation=draw=0;
            frame=Rotation(yaw);origin=Indoors.Root(p);
            wrap.visible=armour||wizard||apron;
            shade.visible=true;
            shield.visible=p.equipped;
            sword.visible=tool.visible=book.visible=false;
            var step=Sin(phase+t*3.18f);
            var hip=P(.018f*lean,.90f+.004f*step-.019f*clap*(1+beat),0);
            var headTurn=Rotation(5*Sin(phase+t*2.28f),-8-19*look+4*clap*beat+1.8f*step,2*lean);
            Trunk(hip,Rotation(3*lean,1.4f*step+2*clap,-1.8f*lean),headTurn,Rotation(0,6));
            if(p.Child)head.scale*=1+(18-p.age)*.024f;
            if(apron)wrap.Place(body,default);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                PlaceLeg(i,P(s*.117f,0,s*.056f),s*7);
                V a=P((armour?.352f:.281f)*s,.799f,.158f+.045f*Sin(phase+1.71f*t+s));
                V b=P(s*(.038f+.126f*(1+beat)),1.34f+.064f*beat,.455f);
                PlaceArm(i,V.Lerp(a,b,clap));
            }
            return true;
        }
    }
}
