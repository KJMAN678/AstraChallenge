using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;
using static Lune.Art.LightShapes;
using static Lune.Art.CombatMotion;

namespace Lune.Art
{
    public sealed class Sparks : Model
    {
        // Reuse immutable geometry and a bounded number of instances. No
        // particle simulation, so pausing, skipping frames and panning are safe.
        sealed class Batch
        {
            readonly Piece[] instances;
            int used;
            public Batch(Sparks owner,Geo mesh,int count)
            {
                instances=new Piece[count];
                for(int i=0;i<count;i++)
                {
                    var part=owner.Add(mesh,Surface.Flare);
                    part.visible=false;instances[i]=part;
                }
            }
            public void Show(V at,Q rotation,float scale,float brightness=1)
            {
                if(scale<.004f || brightness<.004f || used==instances.Length)return;
                var m=instances[used++];
                m.visible=true;m.position=at;m.rotation=rotation;m.scale=scale;m.brightness=brightness;
            }
            public void Clear()
            {
                while(used>0)instances[--used].visible=false;
            }
        }
        readonly List<Batch> batches=new List<Batch>();
        readonly Batch blade,heavy,claw,ground,guard,glint,burst,snow,flame,ice,petals;
        readonly Batch[] seals=new Batch[3],lights=new Batch[3];
        readonly Func<int,Walker> visible;
        public Sparks(Func<int,Walker> visible=null)
        {
            this.visible=visible;
            Batch Pool(Geo mesh,int count=12)
            {
                var batch=new Batch(this,mesh,count);batches.Add(batch);return batch;
            }
            blade=Pool(Slash("Silver edge",0x58d7ff));
            heavy=Pool(Slash("Sun arc",Gold));
            claw=Pool(Scratches());
            ground=Pool(Ring("Landing wave",Gold,36));
            guard=Pool(Ring("Guard barrier",Blue,6,true));
            glint=Pool(Star("Blade glint",Gold),24);
            burst=Pool(Burst("Impact sparks",Gold));
            snow=Pool(Burst("Ice shards",Blue,true));
            flame=Pool(Comet("Fire bolt",Fire,false));
            ice=Pool(Comet("Frost lance",Blue,true));
            petals=Pool(Petals());
            for(int i=0;i<3;i++)
            {
                int tint=i==0?Fire:i==1?Blue:Green;
                string name=i==0?"Ember":i==1?"Frost":"Heal";
                seals[i]=Pool(Ring(name+" seal",tint,32,true));
                lights[i]=Pool(Star(name+" glow",tint),20);
            }
        }
        static int Element(AttackKind kind)=>kind==AttackKind.Heal?2:kind==AttackKind.Frost?1:0;
        static V Floor(Spot at)=>P(at,Town.Height(at)+.042f);
        static bool InFrame(Lens lens,V point,float margin)
        {
            var screen=lens.Project(point);
            return Math.Abs(screen.X-.5f)<.5f+margin/lens.width &&
                   Math.Abs(screen.Y-.5f)<.5f+margin/lens.height;
        }
        internal void Reset()
        {
            foreach(var batch in batches)batch.Clear();
        }
        public void Tick(World world,Lens lens,float f)
        {
            Reset();
            foreach(var p in world.Data.people)
            {
                // Playback rounds a nearly-complete tick up. A tiny negative
                // remainder must not suppress the first frame of the impact.
                float age=(world.Now-p.contactAt+Math.Max(0,f))/World.Hz;
                bool recent=age>=0 && age<.62f;
                if(p.battle<0 && !recent)continue;
                if(recent && InFrame(lens,Floor(p.contactPoint)+Y(1),2))
                    Impact(p,age);
                var m=new CombatMotion(p,world.Now,f);
                if(!m.active || m.interrupted || !InFrame(lens,Floor(p.Ground)+Y(1),m.spell?6:3))continue;
                var actor=visible?.Invoke(p.id);
                if(m.spell)
                {
                    if(p.castingAt>=0 && m.time<0)
                        Cast(p,world.PersonAt(p.castingAt),actor,m.time);
                }
                else if(p.technique==AttackKind.Claw)
                {
                    float size=Window(m.time,-.138f,-.012f,.052f,.19f);
                    var direction=Rad(p.heading*Deg);
                    var root=Floor(p.Ground)+direction*1.245f+Y(1.012f-m.time*1.94f)-Lens.Forward*.37f;
                    float side=V.Dot(direction,Lens.Right)>0?1:-1;
                    claw.Show(root,Lens.Orientation*Rotation(0,0,side*41),size);
                }
                else if(actor!=null && actor.Drawn)
                {
                    float size=Window(m.time,-.193f,-.041f,.096f,.257f)*actor.Scale;
                    var edge=actor.edgeFrame;
                    var tip=actor.Hilt+V.Transform(Z(.973f*actor.Scale),edge);
                    var pivot=tip-V.Transform(Z(Radius*size),edge);
                    (m.leap?heavy:blade).Show(pivot,edge,size);
                    glint.Show(tip,Lens.Orientation*Rotation(0,0,34+m.time*210),
                        Window(m.time,-.38f,-.25f,-.188f,-.089f)*(m.leap?.49f:.23f));
                }
            }
        }
        void Cast(Person p,Person target,Walker actor,float time)
        {
            if(target==null)return;
            int k=Element(p.technique);
            var source=Floor(p.Ground);
            float phase=Rise(time,-.8f,-.328f);
            seals[k].Show(source,Rotation(time*91),.736f*phase*(1-Rise(time,-.29f,0)));
            V from=actor?.CastingPoint??source+Y(1.34f);
            V to=Floor(target.Ground)+Y(.925f);
            float travel=Math.Clamp((time+.32f)/.32f,0,1);
            var point=V.Lerp(from,to,travel)+Y((k==2?.64f:k==1?.057f:.35f)*Sin(travel*Tau*.5f));
            float strength=phase*(1-.26f*travel);
            lights[k].Show(point,Lens.Orientation*Rotation(0,0,152*time),.74f*strength);
            if(travel<=0 || k==2)return;
            V d=to-from;
            float yaw=(float)Math.Atan2(d.X,d.Z)/Deg;
            float vertical=d.Y+(k==1?.18f:1.1f)*Cos(Tau*.5f*travel);
            float pitch=-(float)Math.Atan2(vertical,Math.Sqrt(d.X*d.X+d.Z*d.Z))/Deg;
            (k==0?flame:ice).Show(point,Rotation(yaw,pitch,travel*233),.95f*Rise(travel,0,.19f));
        }
        void Impact(Person p,float t)
        {
            var floor=Floor(p.contactPoint);
            var center=floor+Y(.925f)-Lens.Forward*.27f;
            var spin=Lens.Orientation*Rotation(0,0,13+58*t);
            if(p.contactKind==AttackKind.Heal)
            {
                float lift=Rise(t,0,.62f);
                float fade=1-Rise(t,.31f,.62f);
                seals[2].Show(floor+Y(.11f+1.2f*lift),Rotation(205*t),(.47f+.22f*lift),fade);
                petals.Show(floor+Y(.19f+lift),Rotation(92*t),1,fade);
                lights[2].Show(center,spin,.76f*fade);
                return;
            }
            float flash=1-Rise(t,.042f,.314f);
            float spread=.23f+.87f*Rise(t,-.05f,.361f);
            float fadeOut=1-Rise(t,.105f,.39f);
            if(p.blocked)
            {
                var side=(p.Ground-p.contactPoint).Unit;
                center+=P(side)*.39f;
                guard.Show(center,Rotation((float)Math.Atan2(side.x,side.z)/Deg,90),.66f*Rise(t,-.06f,.11f),fadeOut);
                lights[1].Show(center,spin,.78f*flash);
                return;
            }
            bool slam=p.contactKind==AttackKind.Crush || p.job==Profession.Hero;
            if(slam)ground.Show(floor,Rotation(47*t),1.19f*spread,fadeOut);
            if(p.contactKind==AttackKind.Frost || p.contactKind==AttackKind.Ember)
                lights[Element(p.contactKind)].Show(center,spin,1.58f*flash);
            else glint.Show(center,spin,(slam?1.03f:.73f)*flash);
            (p.contactKind==AttackKind.Frost?snow:burst).Show(center,spin,spread*(slam?1.15f:.86f),fadeOut);
        }
    }
}
