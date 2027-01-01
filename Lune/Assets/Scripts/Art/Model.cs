using System;
using System.Collections.Generic;
using V=System.Numerics.Vector3;
using Q=System.Numerics.Quaternion;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public enum Surface { Solid, Water, Stream, Canopy, Glow, Shade, Grass, Spark, Glass, House, Room, Weather, Vapor, GlowGlass, Vault, Rune, Flare }
    public sealed class Piece
    {
        public Geo mesh;
        public Surface surface;
        public V position;
        public Q rotation=Q.Identity;
        public float scale=1,brightness=1;
        public bool visible=true;
        public bool casts=true;
        public Piece(Geo shape, Surface mat=Surface.Solid)
        {
            mesh=shape;surface=mat;
            casts=mat==Surface.Solid || mat==Surface.Canopy || mat==Surface.House || mat==Surface.Room || mat==Surface.Vault;
        }
        public V World(V offset)=>position+V.Transform(offset*scale,rotation);
        public void Place(Piece parent,V local,Q turn)
        {
            position=parent.World(local);
            rotation=parent.rotation*turn;
            scale=parent.scale;
        }
        public void Place(Piece parent,V local)=>Place(parent,local,Q.Identity);
    }

    public class Model
    {
        public readonly List<Piece> pieces = new List<Piece>();
        public Piece Add(Geo geo,Surface mat=Surface.Solid)
        {
            var p=new Piece(geo,mat);
            pieces.Add(p);return p;
        }
        protected Piece Add(string label,Surface mat=Surface.Solid) =>Add(new Geo(label),mat);
    }

    public sealed class Lens
    {
        public const float Azimuth=Town.ViewAngle, Elevation=33;
        public float height=8.35f;
        public float width=14.85f;
        public V focus=P(.15f,.71f,.1f);
        public static readonly Q Orientation=Rotation(Azimuth,Elevation);
        public static readonly V Right=V.Transform(V.UnitX,Orientation), Up=V.Transform(V.UnitY,Orientation),
            Forward=V.Transform(V.UnitZ,Orientation);
        // Project the playable land, not the decorative hills beyond its edges.
        // Reserve headroom for the towers and a clear margin around the map.
        static readonly Footprint land=Town.Outdoor;
        static readonly V span=P(land.x1-land.x0,9,land.z1-land.z0);
        public static readonly V MapCentre=P((land.x0+land.x1)*.5f,2,(land.z0+land.z1)*.5f);
        public const float LocalHeight=25, MaxHeight=360;
        static float Extent(V axis)=>V.Dot(V.Abs(axis),span)+6;
        static readonly float mapWidth=Extent(Right),mapHeight=Extent(Up);
        static float Fit(float aspect)=>Math.Min(MaxHeight,Math.Max(mapHeight,mapWidth/aspect));
        public float Limit {get;private set;}=Fit(16f/9);
        public bool Overview=>height==Limit && V.DistanceSquared(focus,MapCentre)<.000001f;
        public float EyeDistance=>Math.Max(46,height*.5f*Up.Y/-Forward.Y+16);
        public void Resize(int w,int h)
        {
            float aspect=(float)Math.Max(1,w)/Math.Max(1,h);
            bool fit=Overview;
            Limit=Fit(aspect);
            if(fit || height>Limit)ShowMap();
            width=height*aspect;
        }
        public void ShowMap()
        {
            height=Limit;
            focus=MapCentre;
        }
        public V TrackingTarget(V at)
        {
            if(height<=LocalHeight)return at;
            if(height>=Limit)return MapCentre;
            return V.Lerp(at,MapCentre,(height-LocalHeight)/(Limit-LocalHeight));
        }
        public V Project(V pos)
        {
            V d=pos-focus;
            return P(V.Dot(d,Right)/width+.5f,.5f-V.Dot(d,Up)/height,V.Dot(d,Forward));
        }
        public V OnPlane(float u,float v,float y=0)
        {
            V point=focus+Right*((u-.5f)*width)+Up*((.5f-v)*height);
            return point+Forward*((y-point.Y)/Forward.Y);
        }
    }
}
