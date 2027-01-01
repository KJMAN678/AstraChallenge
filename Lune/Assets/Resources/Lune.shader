Shader "Lune/Painted Stone"
{
    Properties
    {
        _Surface("Surface", Float) = 0
        _Brightness("Light", Float) = 1
        _Write("Depth write", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Src("Source",Float)=1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Destination",Float)=0
    }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float _Surface, _WorldSeconds, _EyeDistance, _Brightness;
        float4 _DayTone, _Market, _Climate, _Tracked, _Lights[8];
        float3 Wiggle(float3 p)
        {
            if (_Surface==3 || _Surface==6)
            {
                float gust=sin(_WorldSeconds*1.61+p.z*1.73+p.x*.91)+.55*sin(_WorldSeconds*3.4+p.y*2.12+p.x*1.4);
                p.x+=gust*(_Surface==3 ? .037:.014)*min(p.y*2.2,1.);
            }
            return p;
        }
        ENDCG
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite [_Write]
            Blend [_Src] [_Dst]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            struct InputData {float4 vertex:POSITION; float3 normal:NORMAL; float4 tint:COLOR;};
            struct Interpolators {
                float4 pos:SV_POSITION;
                float3 w:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 baseColor:COLOR;
                SHADOW_COORDS(2)
                float2 screen:TEXCOORD3;
            };
            Interpolators vert(InputData v)
            {
                Interpolators o;
                o.w=Wiggle(mul(unity_ObjectToWorld,v.vertex).xyz);
                o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
                o.screen=o.pos.xy;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.baseColor=v.tint;
                TRANSFER_SHADOW(o)
                return o;
            }
            float rnd(float2 p) {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float field(float2 p) {
                float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(rnd(i),rnd(i+float2(1,0)),f.x),lerp(rnd(i+float2(0,1)),rnd(i+1),f.x),f.y);
            }
            float4 frag(Interpolators i):SV_Target {
                float3 w=i.w,n=normalize(i.n),s=normalize(_WorldSpaceLightPos0.xyz);
                float t=_WorldSeconds,day=_DayTone.x,amber=_DayTone.y,wet=_DayTone.z;
                float3 eye=normalize(UNITY_MATRIX_V[2].xyz);
                float3 base=i.baseColor.rgb;
                if(_Surface==5)return float4(.075,.035,.028,base.r*.65);
                if(_Surface==16)return float4(base*_Brightness,0);
                float material=_Surface;
                float season=_Climate.x;
                if(material==11)return float4(base*(.62+.38*day),_Climate.y==3?.91:.42);
                if(material==3){
                    float3 sight=w-_Tracked.xyz;
                    float along=dot(sight,eye);
                    if(along>.45 && length(sight-eye*along)<1.19)discard;
                }
                bool verdant=base.g>base.r*.93 && base.g>base.b*1.25;
                if(verdant && (material==3 || (material==0 && w.y<.07))) {
                    if(season==1)base*=float3(.86,1.04,1.08);
                    if(season==2)base=lerp(base,float3(base.g*1.63,base.g*.73,base.g*.28),.61+.26*sin(w.x+w.z*.4));
                    if(season==3)base=lerp(base,float3(.46,.49,.40),.52);
                }
                if(season==3 && (material==3 || material==9 || (material==0 && w.y<.12))) {
                    float snow=smoothstep(.47,.85,n.y+field(w.xz*3)*.26);
                    if(w.y<.15 && !verdant)snow*=.28;
                    base=lerp(base,float3(.93,.94,.985),snow*.91);
                }
                float3 sky=float3(.51,.61,.8);
                float a=saturate(n.y*.45+.55);
                float3 bounce=lerp(float3(.65,.46,.38),sky,a);
                float3 light=lerp(float3(1.12,1.055,.93),float3(1.43,.73,.44),amber);
                float grit=field(w.xz*14+w.y*float2(4.7,21.9));
                float lit=SHADOW_ATTENUATION(i);
                float wrap=saturate((dot(n,s)+.11)/1.11);
                float3 ambient=bounce*(.68+.27*a)*(1-.16*wet);
                float3 direct=light*wrap*lerp(.035,1.,lit)*(1-.77*wet);
                float3 shade=lerp(float3(.275,.36,.584)*(.82+.12*a),ambient+direct*.63,day);
                float3 color=base*shade;
                float3 h=normalize(eye+s);
                float edge=pow(saturate(1-abs(dot(n,eye))),4.);
                color+=light*(.02+.04*edge)*pow(saturate(dot(n,h)),12.)*day*lit;
                color*=.966+grit*.054+rnd(i.pos.xy)*.017;
                if(_Surface==1||_Surface==2) {
                    float foam=field(float2(w.x*7,w.z*3.6+t*.74)+w.y*9);
                    float ripple=sin(w.z*19+foam*6+t*2.8+w.x*.82);
                    float crest=smoothstep(.965,1.,ripple)*smoothstep(.4,.69,foam);
                    if(_Surface==1) {
                        color+=float3(.25,.43,.44)*(.13*foam+.75*crest)*(.3+lit*.7)*day;
                        color+=float3(.03,.065,.08)*(.7+ripple*.29);
                    } else color=lerp(color,float3(.91,.99,1),(.36+.44*sin(w.y*32+w.x*24+t*8))*day);
                }
                if(_Surface==4||_Surface==7)color=lerp(color,base*(1.38-day*.3),.95);
                float3 toLamp=w-_Market.xyz;
                color+=float3(1,.55,.15)*base*(2.1-1.6*day)/(1+dot(toLamp,toLamp)*2.8);
                float night=1-day;
                if(night>.01 || material==10) {
                    float energy=0;
                    for(int j=0;j<8;j++){
                        float3 dir=_Lights[j].xyz-w;
                        float d2=dot(dir,dir);
                        energy+=saturate(1-d2*.048f)*(.3+.7*saturate(dot(n,dir)*rsqrt(d2+.013f)))/(1+d2*.62f);
                    }
                    float glow=night*(1.74*energy+.064)+.16*energy;
                    if(material==10)glow=.18+.34*night+(.19+.49*night)*energy;
                    color+=float3(1,.65,.29)*base*glow;
                    if((material==9 || material==10) && length(i.baseColor.rgb-float3(.21569,.34902,.51373))<.002) {
                        color=lerp(color,float3(1,.69,.30)*(.8+.18*sin(2.6*t+w.x*4)*.18),.93*night);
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
                    if(_Climate.z>.5) {
                        float lightFromMoon=saturate(dot(n,float3(.57,.72,-.39))*.72+.32);
                        float beam=.32+.54*lightFromMoon+.20*edge;
                        color*=float3(1.12,.80,.87);
                        color+=base*float3(.71,.117,.088)*beam+float3(.056,.004,.012)*beam;
                        if(material==1)color+=float3(.26,.039,.035)*(.85+.15*sin(w.x*12+t*3));
                    }
                    if(_Climate.z<-.5) {
                        float passing=.96+.04*sin(.48*t+w.z*.23+w.x*.18);
                        color*=float3(.79,.89,1.04)*passing;
                        color+=float3(.031,.047,.061);
                    }
                }
                if(material==15)color=base*(1.35+.24*sin(3.37*t+w.x+.31*w.z))+float3(.021,.04,.061);
                float dist=dot(w-_WorldSpaceCameraPos,-eye)-_EyeDistance;
                color=lerp(color,lerp(float3(.12,.21,.34),float3(.83,.855,.81),day),
                    saturate((dist-2)*.011+length(i.screen)*.016));
                color*=1-.045*dot(i.screen,i.screen);
                return float4(color,_Surface==8?.30:1.);
            }
            ENDCG
        }
        Pass
        {
            Tags {"LightMode"="ShadowCaster"}
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_shadowcaster
            struct Interp {V2F_SHADOW_CASTER;};
            Interp depthVert(appdata_base v) {
                Interp o;
                v.vertex=mul(unity_WorldToObject,float4(Wiggle(mul(unity_ObjectToWorld,v.vertex).xyz),1));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 depthFrag(Interp i):SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
