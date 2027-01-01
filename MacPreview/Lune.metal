#include <metal_stdlib>
using namespace metal;

struct Vertex { packed_float3 position; packed_float3 normal; uint rgb; };
struct Uniforms {
    float4 target, horizontal, vertical, sun, lamp, time, climate, tracked, lights[8]; // lens width and height in .w
};
struct Part { float4 pos, rot; };
struct Raster {
    float4 position [[position]];
    float3 world, normal;
    float3 color;
    float2 screen;
    float surface [[flat]];
};

float3 turn(float3 v, float4 q){return v + 2*cross(q.xyz, cross(q.xyz,v)+q.w*v);}
float4 solar(float3 w,constant Uniforms& u){
    float3 s=u.sun.xyz;
    float3 right=normalize(cross(float3(0,1,0),-s));
    float3 d=w-u.target.xyz;
    return float4(dot(d,right)/u.sun.w,dot(d,cross(-s,right))/u.sun.w, .5f-dot(d,s)/90,1);
}
float rnd(float2 p) {
    float3 v=fract(p.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return fract((v.x+v.y)*v.z);
}
float noise(float2 p) {
    float2 i=floor(p),f=fract(p);f=f*f*(3-2*f);
    return mix(mix(rnd(i),rnd(i+float2(1,0)),f.x),mix(rnd(i+float2(0,1)),rnd(i+1),f.x),f.y);
}
float3 displaced(float3 w, float material,float time) {
    if(material==3 || material==6) {
        float gust=sin(time*1.61f+w.z*1.73f+w.x*.91f)+.55f*sin(time*3.4f+w.y*2.12f+w.x*1.4f);
        w.x+=gust*(material==3?.037f:.014f)*min(w.y*2.2f,1.f);
    }
    return w;
}
vertex float4 shadowVert(uint id [[vertex_id]], const device Vertex* v [[buffer(0)]],
        constant Uniforms& u [[buffer(1)]],constant Part& part [[buffer(2)]]) {
    float3 w=turn(float3(v[id].position)*part.pos.w,part.rot)+part.pos.xyz;
    return solar(displaced(w,float(v[id].rgb>>24),u.time.x),u);
}
vertex Raster shapeVert(uint id [[vertex_id]], const device Vertex* v [[buffer(0)]],
        constant Uniforms& u [[buffer(1)]],constant Part& part [[buffer(2)]]) {
    uint tint=v[id].rgb;
    Raster o;
    o.surface=float(tint>>24);
    float3 w=turn(float3(v[id].position)*part.pos.w,part.rot)+part.pos.xyz;
    o.world=displaced(w,o.surface,u.time.x);
    o.normal=turn(float3(v[id].normal),part.rot);
    o.color=float3((tint>>16)&255,(tint>>8)&255,tint&255)/255;
    float3 d=o.world-u.target.xyz;
    o.screen=2*float2(dot(d,u.horizontal.xyz)/u.horizontal.w, dot(d,u.vertical.xyz)/u.vertical.w);
    o.position=float4(o.screen,.5f+dot(d,cross(u.horizontal.xyz,u.vertical.xyz))/max(160.f,2*u.vertical.w+32.f),1);
    return o;
}
float obscured(float3 w,float3 n,depth2d<float> shadow, constant Uniforms& u) {
    constexpr sampler sample(compare_func::less_equal,filter::linear,address::clamp_to_edge);
    float4 coord=solar(w+n*(.011f*u.sun.w/14),u);
    float2 uv=coord.xy*float2(.5,-.5)+.5;
    float weight=saturate((.49f-max(abs(uv.x-.5f),abs(uv.y-.5f)))*18);
    if(weight==0)return 1;
    float px=1.f/shadow.get_width();
    float z=coord.z-.000055f*(u.sun.w/14);
    float lit=0;
    const float2 diskOffsets[9]={float2(0,0),float2(.52,.24),float2(-.62,-.25),float2(.24,-.59),
        float2(-.26,.59),float2(.89,-.4),float2(.42,.88),float2(-.83,.4),float2(-.44,-.87)};
    for(int i=0;i<9;i++)lit+=shadow.sample_compare(sample,uv+diskOffsets[i]*px*2.2f,z);
    return mix(1.f,lit/9.f,weight);
}
fragment float4 flareFrag(Raster in [[stage_in]],constant float& brightness [[buffer(2)]]) {
    return float4(in.color*brightness,0.);
}
fragment float4 shapeFrag(Raster in [[stage_in]], constant Uniforms& u [[buffer(1)]],
        depth2d<float> shadows [[texture(0)]]) {
    float3 w=in.world,n=normalize(in.normal),s=u.sun.xyz;
    float t=u.time.x,day=u.time.y, amber=u.time.z,wet=u.time.w;
    float3 eye=-cross(u.horizontal.xyz,u.vertical.xyz);
    float3 base=in.color;
    if(in.surface==5) return float4(.075,.035,.028,in.color.r*.65);
    float material=in.surface;
    float season=u.climate.x;
    if(material==11)return float4(base*(.62+.38*day),u.climate.y==3?.91:.42);
    if(material==3){
        float3 sight=w-u.tracked.xyz;
        float along=dot(sight,eye);
        if(along>.45 && length(sight-eye*along)<1.19)discard_fragment();
    }
    bool verdant=base.g>base.r*.93 && base.g>base.b*1.25;
    if(verdant && (material==3 || (material==0 && w.y<.07))) {
        if(season==1)base*=float3(.86,1.04,1.08);
        if(season==2)base=mix(base,float3(base.g*1.63,base.g*.73,base.g*.28),.61+.26*sin(w.x+w.z*.4));
        if(season==3)base=mix(base,float3(.46,.49,.40),.52);
    }
    if(season==3 && (material==3 || material==9 || (material==0 && w.y<.12))) {
        float snow=smoothstep(.47,.85,n.y+noise(w.xz*3)*.26);
        if(w.y<.15 && !verdant)snow*=.28;
        base=mix(base,float3(.93,.94,.985),snow*.91);
    }
    float3 sky=float3(.51,.61,.80);
    float a=saturate(n.y*.45+.55);
    float3 bounce=mix(float3(.65,.46,.38),sky,a);
    float3 light=mix(float3(1.12,1.055,.93),float3(1.43,.73,.44),amber);
    float grit=noise(w.xz*14+w.y*float2(4.7,21.9));
    float l=obscured(w,n,shadows,u);
    float wrap=saturate((dot(n,s)+.11)/1.11);
    float3 ambient=bounce*(.68+.27*a)*(1-.16*wet);
    float3 direct=light*wrap*mix(.035,1.,l)*(1-.77*wet);
    float3 shade=mix(float3(.275,.36,.584)*(.82+.12*a),ambient+direct*.63,day);
    float3 color=base*shade;
    float3 h=normalize(eye+s);
    float edge=pow(1-abs(dot(n,eye)),4.f);
    color+=light*(.02+.04*edge)*pow(saturate(dot(n,h)),12.f)*day*l;
    color*=.966f+grit*.054f+rnd(in.position.xy)*.017f;
    if(in.surface==1 || in.surface==2) {
        float foam=noise(float2(w.x*7,w.z*3.6+t*.74)+w.y*9);
        float ripple=sin(w.z*19+foam*6+t*2.8+w.x*.82);
        float crest=smoothstep(.965,1.,ripple)*smoothstep(.40,.69,foam);
        if(in.surface==1) {
            color+=float3(.25,.43,.44)*(.13f*foam+.75f*crest)*(.3f+l*.7f)*day;
            color+=float3(.03,.065,.08)*(.7+ripple*.29);
        }else color=mix(color,float3(.91,.99,1),(.36f+.44f*sin(w.y*32+w.x*24+t*8))*day);
    }
    if(in.surface==4||in.surface==7)color=mix(color,base*(1.38f-day*.3f),.95f);
    float lightPool=1/(1+dot(w-u.lamp.xyz,w-u.lamp.xyz)*2.8f);
    color+=float3(1,.55,.15)*base*lightPool*(2.1f-1.6f*day);
    float night=1-day;
    if(night>.01 || material==10) {
        float energy=0;
        for(int j=0;j<8;j++){
            float3 dir=u.lights[j].xyz-w;
            float d2=dot(dir,dir);
            energy+=saturate(1-d2*.048f)*(.3+.7*saturate(dot(n,dir)*rsqrt(d2+.013f)))/(1+d2*.62f);
        }
        float glow=night*(1.74*energy+.064)+.16*energy;
        if(material==10)glow=.18+.34*night+(.19+.49*night)*energy;
        color+=float3(1,.65,.29)*base*glow;
        if((material==9 || material==10) && length(in.color-float3(.21569,.34902,.51373))<.002) {
            color=mix(color,float3(1,.69,.30)*(.8+.18*sin(2.6*t+w.x*4)*.18),.93*night);
        }
    }
    // The vault receives torchlight and blue reflected light from the mineral seams.
    bool vault=w.x>28.12 && w.x<40.04 && w.z>-2.62 && w.z<6.74 && w.y<4.12;
    bool deep=w.x>23.1 && w.x<41.9 && w.z>-22.81 && w.z<=-2.47 && w.y<4.12;
    if(deep) {
        // The spring lights the west bank. Two lamps frame the treasure.
        bool south=w.z<-12.5;
        float3 key=w-(south?float3(30.98,2.08,-16.18):float3(35.8,1.32,-6.4));
        float3 fill=w-(south?float3(35.02,2.08,-16.18):float3(40.62,1.3,-9.18));
        float3 low=w-float3(25.2,.71,-5.82);
        float3 seam=w-float3(32.1,1.02,-8.02);
        float stream=saturate(1-abs(w.z+12.5)*.224);
        float blue=1/(.59+dot(low,low)*.182)+1/(.65+dot(seam,seam)*.31)+stream*.37;
        float gold=1/(.54+dot(key,key)*.245)+1/(.54+dot(fill,fill)*.245);
        gold*=1+.058*sin(7.02*t+w.x);
        float3 dark=float3(.229,.252,.41)+float3(.16,.153,.171)*a;
        // Keep the candlelit parchment and polished metal below white.
        float3 warmth=float3(.62,.367,.158)*gold;
        float3 ice=float3(.05,.38,.596)*blue;
        float3 lamps=(warmth+ice)*(.61+.39*a);
        color=color*.19+base*(dark+lamps/(1+lamps*.69));
        if(material==1)color+=float3(.012,.089,.134)*(.67+.17*sin(w.z*17+w.x*7+t*1.4));
    }
    else if(vault || material==14) {
        float3 key=w-float3(31.68,1.82,5.11);
        float3 fill=w-float3(36.36,1.82,5.11);
        float3 low=w-float3(35,.62,-1.45);
        float blue=1/(.64+dot(low,low)*.286);
        float gold=1/(.56+dot(key,key)*.44)+1/(.56+dot(fill,fill)*.44);
        gold*=1+.071*sin(7.02*t);
        float pool=saturate(1-length(w.xz-float2(34.55,2.17))*.36);
        float3 dark=float3(.279,.33,.522)+float3(.14,.182,.1)*a+float3(.17,.24,.326)*pool;
        color=color*.201+base*(dark+float3(.88,.356,.096)*gold+float3(.09,.56,.86)*blue);
    }
    // Moonlight catches the upper faces and the edges of armour.
    if(!deep && !vault && material!=14 && material!=15) {
        if(u.climate.z>.5) {
            float lightFromMoon=saturate(dot(n,float3(.57,.72,-.39))*.72+.32);
            float beam=.32+.54*lightFromMoon+.20*edge;
            color*=float3(1.12,.80,.87);
            color+=base*float3(.71,.117,.088)*beam+float3(.056,.004,.012)*beam;
            if(material==1)color+=float3(.26,.039,.035)*(.85+.15*sin(w.x*12+t*3));
        }
        if(u.climate.z<-.5) {
            float passing=.96+.04*sin(.48*t+w.z*.23+w.x*.18);
            color*=float3(.79,.89,1.04)*passing;
            color+=float3(.031,.047,.061);
        }
    }
    if(material==15)color=base*(1.35+.24*sin(3.37*t+w.x+.31*w.z))+float3(.021,.04,.061);
    float dist=dot(w-u.target.xyz,-eye);
    color=mix(color, mix(float3(.12,.21,.34),float3(.83,.855,.81),day),
        saturate((dist-2)*.011f+length(in.screen)*.016f));
    color*=1-.045f*dot(in.screen,in.screen);
    return float4(color,in.surface==8?.30:1.);
}
