using System;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using Mat=System.Numerics.Matrix4x4;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // A pose is specified at the soles and at the centres of the palms, in metres
    // in the actor's facing frame. Solve shoulders and hips after the torso moves.
    public sealed partial class Walker
    {
        Q frame;
        V origin;
        V Here(V local)=>origin+V.Transform(local*size,frame);
        V Local(V world)=>V.Transform(world-origin,Q.Conjugate(frame))/size;
        static float Ease(float t)
        {
            t=Clamp(t);return t*t*(3-2*t);
        }
        static float Rise(float t,float a,float b)=>Ease((t-a)/(b-a));
        static float Window(float t,float a,float b,float c,float d)=>Rise(t,a,b)*(1-Rise(t,c,d));
        static V Cubic(V a,V b,V va,V vb,float s,float length)
        {
            float c=1-s;
            return V.Lerp(a,b,s*s*(3-2*s))+s*c*length*(c*va-s*vb);
        }
        // Orient the local -Y axis along a limb. A second axis fixes axial twist.
        static Q Along(V axis,V across)
        {
            V y=-V.Normalize(axis),z=V.Cross(across,y);
            if(z.LengthSquared()<.00001f)z=V.Cross(V.UnitZ,y);
            z=V.Normalize(z);
            V x=V.Cross(y,z);
            return Q.Normalize(Q.CreateFromRotationMatrix(new Mat(
                x.X,x.Y,x.Z,0,y.X,y.Y,y.Z,0,z.X,z.Y,z.Z,0,0,0,0,1)));
        }
        static V Joint(V a,V b,V pole,float length,float lower)
        {
            V axis=b-a;
            float span=Math.Max(.0001f,axis.Length());
            V line=axis/span;
            float projection=(length*length-lower*lower+span*span)/(.00001f+2*span);
            float radius=(float)Math.Sqrt(Math.Max(0,length*length-projection*projection));
            V bend=pole-line*V.Dot(line,pole);
            if(bend.LengthSquared()<.00001f)bend=V.Cross(line,V.UnitX);
            return a+line*projection+V.Normalize(bend)*radius;
        }
        V PlaceArm(int i,V goal,float open=0,V? elbowHint=null)
        {
            int side=2*i-1;
            float x=side*(armour?.24f:woman?.194f:.214f);
            V shoulder=Local(body.World(P(x,.433f,0)));
            V delta=goal-shoulder;
            // Never lengthen the forearm to reach a prop.
            if(delta.LengthSquared()>.635f*.635f)goal=shoulder+V.Normalize(delta)*.635f;
            if(delta.LengthSquared()<.0121f)goal=shoulder+V.Normalize(delta+Z(.0001f))*.11f;
            var pole=elbowHint??P(side*(.61f+open),-1,-.76f);
            var elbow=Joint(shoulder,goal,pole,.306f,.330f);
            var upper=sleeves[i];var lower=bracers[i];
            upper.position=Here(shoulder);upper.scale=size;
            var across=V.Normalize(V.Cross(elbow-shoulder,goal-elbow))*-side;
            // Set roll from the plane of the elbow, even at a high guard.
            upper.rotation=frame*Along(elbow-shoulder,across);
            lower.position=Here(elbow);lower.scale=size;
            lower.rotation=frame*Along(goal-elbow,across);
            hands[i].Place(lower,Y(-.266f));
            return goal;
        }
        V Palm(int i)=>hands[i].World(Y(-.064f));
        void PlaceLeg(int i,V sole,float toe,float roll=0)
        {
            int side=2*i-1;
            Q lean=Rotation(toe,roll);
            V ankle=sole+V.Transform(P(0,.104f,-.177f),lean)+V.Transform(Z(.177f),Rotation(toe));
            V socket=Local(body.position)+X(.099f*side);
            V axis=ankle-socket;
            if(axis.LengthSquared()>.83999f*.83999f)
                ankle=socket+V.Normalize(axis)*.83999f;
            V knee=Joint(socket,ankle,V.Transform(P(side*.1f,0,1),Rotation(toe)),.42f,.42f);
            var upper=thighs[i];var lower=calves[i];
            V across=V.Transform(V.UnitX,Rotation(toe));
            upper.position=Here(socket);upper.scale=size;
            upper.rotation=frame*Along(knee-socket,across);
            lower.position=Here(knee);lower.scale=size;
            lower.rotation=frame*Along(ankle-knee,across);
            feet[i].position=Here(ankle);feet[i].scale=size;feet[i].rotation=frame*lean;
        }
        void Trunk(V hip,Q torso,Q neck,Q clothPose)
        {
            body.scale=size;body.position=Here(hip);body.rotation=frame*torso;
            head.Place(body,P(0,.661f,.01f),neck);
            wrap.Place(body,Y(.46f),clothPose);
            shade.position=Here(P(hip.X,.002f,hip.Z));shade.scale=size;
            shield.Place(body,P(-.22f,.118f,.042f),Rotation(2,39,-3));
        }
        bool Performance(World w,Person p,float fraction,float dt)
        {
            bool circus=rings!=null && p.act==Intent.Perform && !p.Walking;
            if(rings!=null)for(int k=0;k<rings.Length;k++)rings[k].visible=circus;
            int post=Town.Practising(p);
            if(greatsword!=null)greatsword.visible=post>=0;
            if(!circus && post<0)return false;
            float seconds=(w.Now-p.begun+fraction)/World.Hz;
            float duration=(p.next-p.begun)/(float)World.Hz;
            if(duration<6)duration=32;
            TurnTo(p.heading,dt);
            frame=Rotation(yaw);
            origin=Indoors.Root(p);
            shade.visible=true;
            wrap.visible=post>=0;
            shield.visible=sword.visible=book.visible=false;
            if(post>=0)tool.visible=false;
            walk=sit=interact=salutation=draw=0;
            if(circus)PerformRings(seconds,duration);
            else SwordPractice(new Drill(w,p,fraction),post);
            return true;
        }
    }
}
