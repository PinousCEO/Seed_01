// Vector paint in local coordinates. Each exposure carries its own normalised clock.
// Layers are composited in premultiplied sRGB and returned to the material in straight linear RGB.
#define GOLD float3(1,.77,.23)
#define MILK float3(1,.98,.82)
#define EMBER float3(.98,.26,.13)
#define PLUM float3(.37,.09,.26)
#define NAVY float3(.10,.20,.48)
#define BLUE float3(.24,.54,.96)
#define MINT float3(.55,.98,.93)
#define JADE float3(.14,.50,.40)
#define LIME float3(.73,.96,.32)
#define ROSE float3(.99,.32,.49)
#define VIOLET float3(.57,.31,.92)

float2 spin2(float2 p,float a){float s,c;sincos(a,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);}
float oval(float2 p,float2 r){return (length(p/r)-1)*min(r.x,r.y);}
float edgeLine(float2 p,float2 a,float2 b){
    float2 v=b-a;return length(p-a-v*saturate(dot(p-a,v)/max(dot(v,v),.0001)));
}
void brush(inout float4 ink,float d,float3 color,float aa){
    float cover=saturate(.5-d/aa);
    ink=lerp(ink,float4(color,1),cover);
}
float diamond(float2 p,float2 r){return (dot(abs(p)/r,1)-1)*min(r.x,r.y);}
float gleam(float2 p){
    float2 v=sqrt(abs(p));return (v.x+v.y-1)*.5;
}
float leafShape(float2 p){
    return max(abs(p.y)-(.08+.17*(1-p.x*p.x))*(1-abs(p.x)),abs(p.x)-1);
}
half4 PaintSpell(float4 uv,int art){
    float2 p=uv.xy;
    float aa=clamp(max(fwidth(p.x),fwidth(p.y)),.008,.10);
    float t=uv.z, seed=uv.w;
    float grow=1-pow(1-saturate(t*4.8),3);
    float end=smoothstep(.68,1,t);
    float swell=.36+.64*grow+.07*sin(t*12)*exp(-3*t);
    float4 ink=0;
    if(art==0){ // A firebird opens its wings on contact; the feathers peel apart.
        float2 q=p/(swell*.82);q.y+=.13-.53*t*t;
        float2 wing=float2(abs(q.x),q.y);
        for(int j=0;j<4;j++){
            float f=j/3.;float2 base=float2(.12,.01-.065*j);
            float2 tip=float2(.94-.105*j,.64-.19*j+sin(t*8)*.11+end*.31);
            float u=saturate((wing.x-base.x)/(tip.x-base.x));
            float spine=lerp(base.y,tip.y,u)-sin(u*3.14159)*(.22-.03*j);
            float w=sin(u*3.14159)*(.15-.015*j)*(1-end);
            float d=max(abs(wing.y-spine)-w,max(base.x-wing.x,wing.x-tip.x));
            brush(ink,d-.017*(1-end),PLUM,aa);
            brush(ink,d,lerp(EMBER,GOLD,u*.68),aa);
            brush(ink,d+w*.60,MILK,aa);
        }
        float2 head=q-float2(0,.20);
        brush(ink,diamond(head,float2(.15,.38))+.15*end,GOLD,aa);
        brush(ink,diamond(head-float2(.10,.11),float2(.17,.055))+.09*end,MILK,aa);
    }else if(art==1 || art==11){ // Incandescent nucleus with curved, torn streamers.
        float2 q=p; q.y-=.27;
        for(int j=0;j<3;j++){
            float f=j-1, h=saturate(-q.y/1.18);
            float x=f*.28*(1-h)+.18*h*sin(h*6-t*12+f);
            float w=(.15+.04*cos(h*13-t*11+f))*(1-h);
            brush(ink,max(abs(q.x-x)-w,max(q.y,-1.17-q.y)),j==1?GOLD:EMBER,aa);
        }
        q.y*=1.38;float r=length(q);
        brush(ink,r-.49,art==1?PLUM:EMBER,aa);
        brush(ink,r-.45,art==1?float3(.50,.18,.29):GOLD,aa);
        float seam=abs(r-.32-.073*sin(atan2(q.y,q.x)*3+t*8));
        brush(ink,max(r-.43,seam-.067),MILK,aa);
        brush(ink,abs(oval(spin2(q,-.52),float2(.73,.24)))-.041,GOLD,aa);
    }else if(art==10){ // Impact crater flings a scalloped crown up and out.
        float2 q=p;q.y+=.14;float r=length(q*float2(1,1.7));
        float a=atan2(q.y*1.7,q.x);
        float outer=.22+.62*grow+.10*cos(8*a+.5*sin(3*a));
        brush(ink,max(r-outer,outer-r-.25*(1-end)),EMBER,aa);
        brush(ink,abs(r-outer+.035)-.027*(1-end),GOLD,aa);
        for(int j=0;j<7;j++){
            float ang=.22+j*.44;float2 dir=float2(cos(ang),sin(ang));
            float2 centre=dir*(.29+.52*t);float2 v=spin2(q-centre,-ang);
            brush(ink,diamond(v,float2(.20,.085)*(1-.85*end)),(j&1)==0?MILK:PLUM,aa);
        }
    }else if(art==2){ // Opposing serrated jaws close across the target, then fly apart.
        float2 q=spin2(p,.41+end*.34)/.76;float gap=.31+.51*(1-grow)-.29*exp(-95*(t-.29)*(t-.29))+end*.57;
        float2 v=float2(q.x,abs(q.y)-gap);float x=abs(v.x);
        float bend=.13+.43*x*x;float tooth=1-abs(frac(v.x*3.7+.5)-.5)*2;
        v.y+=.10*end*sin(floor((v.x+1)*6)*13);float shape=max(x-(.33+.46*grow),max(v.y-bend-.12,bend-v.y-.13-.30*tooth));
        brush(ink,shape-.019,NAVY,aa);brush(ink,shape,BLUE,aa);
        brush(ink,max(shape, v.y-bend+.03),MINT,aa);
        brush(ink,max(shape,abs(v.y-bend-.076)-.028),MILK,aa);
        float crack=abs(frac(v.x*3.6+v.y*.91)-.50);
        ink*=smoothstep(.005,.025+end*.24,crack);
    }else if(art==3){ // A corkscrew of snow with a hollow centre, narrowing toward the foot.
        float2 q=p/swell;float v=q.y+.04-.25*t;
        for(int j=0;j<3;j++){
            float phase=v*6.1-t*11+j*2.094;
            float w=(.46+.25*v)*cos(phase);
            float rad=(.073+.055*sin(phase))*(1-end);
            float d=max(abs(q.x-w)-rad,abs(v)-.78);
            d=max(d,.12-sin(phase+.9));
            brush(ink,d-.013*(1-end),BLUE,aa);
            brush(ink,d,lerp(MINT,MILK,.5+.5*sin(phase)),aa);
        }
    }else if(art==4 || art==5){ // Independent leader, return stroke and short branches.
        float v=p.y*.5+.5;float front=saturate(t*2.15);
        float reach=max(v-front,-v);
        float cell=v*8, k=floor(cell), f=frac(cell);
        float phase=floor(t*3)*1.3+seed;
        float zig=lerp(sin(k*17+phase),sin((k+1)*17+phase),f)*sin(v*3.14159);
        float spine=.49*zig, w=(.12+.10*pow(abs(sin(t*13)),4))*(1-end);
        float d=max(abs(p.x-spine)-w,reach*4);
        brush(ink,d-.052*(1-end),VIOLET,aa);brush(ink,d,MINT,aa);brush(ink,d+w*.55,MILK,aa);
        for(int j=0;j<3;j++){
            float h=(j+2)*.125, root=.49*sin((j+2)*17+phase)*sin(h*3.14159);
            float signX=(j&1)==0?1:-1;
            float2 a=float2(root,h), b=a+float2(.38*signX,.064),c=b+float2(.17*signX,art==5?.14:-.035);
            float side=min(edgeLine(float2(p.x,v),a,b),edgeLine(float2(p.x,v),b,c));
            brush(ink,max(side-.027*(1-end),reach*4),art==5?GOLD:VIOLET,aa);
        }
        if(art==4)brush(ink,diamond(float2(p.x-spine,v-frac(t*2.3)),float2(.33,.09)),MILK,aa);
    }else if(art==6){ // A briar rose uncurls, with alternating leaf backs and red petals.
        float2 q=p/swell;float r=length(q),a=atan2(q.y,q.x)+t*2;
        for(int j=0;j<5;j++){
            float2 v=spin2(q,j*1.2566+t*1.4);
            float d=leafShape((v-float2(.48,.06*sin(v.x*6)))/float2(.47,.83));
            brush(ink,d+.19*end,JADE,aa);brush(ink,max(d+.19*end,abs(v.y)-.022),LIME,aa);
        }
        float petal=.38+.14*cos(5*a-3*r)+.05*cos(10*a);
        brush(ink,r-petal+.37*end,PLUM,aa);
        brush(ink,r-petal+.035+.37*end,ROSE,aa);
        brush(ink,max(r-petal+.05,abs(r-.17-.085*sin(a*3-r*8))-.039)+.12*end,GOLD,aa);
    }else if(art==7){ // Poison boils into a skull. Eye sockets cut through its moving vapour.
        float2 q=p/(swell*.88); q.y-=.38*t;q.x+=.11*sin(5*q.y+t*9)+.14*end*sin(12*q.y-t*7);
        float d=oval(q-float2(0,.15),float2(.59,.49));
        d=min(d,oval(q+float2(0,.23),float2(.37,.34)));
        for(int j=0;j<5;j++){
            float a=j*1.38+t*1.7;
            float2 c=float2(.50*cos(a),.40*sin(a)+.13);
            d=min(d,length(q-c)-.18-.045*sin(t*9+j));
        }
        float sockets=oval(spin2(float2(abs(q.x)-.235,q.y-.11),-.36),float2(.14,.095));
        d=max(d,-sockets); d=max(d,-diamond(q+float2(0,.09),float2(.068,.09)));
        d=max(d,-max(abs(abs(q.x)-.12)-.026,q.y+.30));
        d=max(d,.11*end-abs(frac((q.y+q.x*.34)*2.2-t*.4)-.5));
        brush(ink,d+.23*end,VIOLET,aa);brush(ink,d+.06+.23*end,JADE,aa);
        brush(ink,max(d+.09+.23*end,.06-q.y-.15*sin(q.x*7+t*4)),LIME,aa);
    }else if(art==8){ // Solar lens above the battlefield, focusing onto the endpoint.
        float v=saturate((.69-p.y)/1.69);
        float d=max(abs(p.x)-(.028+.27*(1-v)*(1-v))*grow*(1-end),max(p.y-.69,-1-p.y));
        brush(ink,d,GOLD,aa);brush(ink,d+.029,MILK,aa);
        float2 q=p-float2(0,.70);
        brush(ink,abs(oval(q,float2(.80,.17)*swell))-.037*(1-end),GOLD,aa);
        brush(ink,abs(oval(q,float2(.52,.11)*swell))-.019*(1-end),MILK,aa);
        for(int j=-2;j<=2;j++)brush(ink,diamond(q-float2(j*.26,.06*cos(j)),float2(.062,.12)*(1-.90*end)),MILK,aa);
    }else if(art==9){ // Hinged panes of a gilded fan unfold from a common pivot.
        float2 q=p-float2(0,-.53);float r=length(q),a=atan2(q.x,q.y);
        float limit=.10+grow*1.18-end*.66;
        float seam=abs(frac(a/.31+.5)-.5)*.31*r;
        float rim=.96+.07*cos(a/.31*6.283);
        float d=max(abs(a)-limit,r-rim);
        brush(ink,max(d,.15-r),JADE,aa);
        brush(ink,max(d,max(.49+.12*cos(a*10)-r,-seam+.024)),MINT,aa);
        brush(ink,max(d,min(seam-.027,abs(r-rim+.045)-.026)),GOLD,aa);
        brush(ink,gleam((q-float2(0,.21))/.29),MILK,aa);
    }else if(art==12){
        brush(ink,diamond(p,float2(.62,.91)),BLUE,aa);
        brush(ink,max(diamond(p,float2(.62,.91)),p.x+.16*p.y),MINT,aa);
    }else if(art==13){
        float2 q=spin2(p,t*4);
        brush(ink,oval(q,float2(.60,.76)),JADE,aa);
        brush(ink,abs(oval(spin2(q,.57),float2(.84,.24)))-.07,LIME,aa);
    }else{
        float2 q=spin2(p,.22*t)/swell;
        brush(ink,gleam(q)+end*.53,GOLD,aa);
        brush(ink,gleam(q*1.8)+end*.53,MILK,aa);
    }
    // Flecks break away on independent ballistic arcs, catching light before dropping.
    // Keep the centre open and leave the long travelling strokes uncluttered.
    if(art==0 || art==2 || art==3 || art==6 || art==7 || art==9 || art==10){
        float3 accent=art==2||art==3?MINT:art==6?ROSE:art==7?LIME:GOLD;
        for(int n=0;n<10;n++){
            float h=frac(n*.61803+seed);
            float age=saturate((t-h*.23)*1.42);
            float theta=n*2.39996+seed*2;
            float2 dir=float2(cos(theta),sin(theta));
            float2 centre=dir*(.13+(.52+.35*h)*(1-pow(1-age,2)));
            centre.y+=age*(.46-.74*age);
            if(art==7 || art==3)centre.y+=age*.38;
            float2 z=spin2(p-centre,-theta+age*(art==2?3:.7));
            float size=.025+.075*sin(age*3.14159);
            float d=diamond(z,float2(size*(1.7+h),size*.47));
            brush(ink,d,accent,aa);
            brush(ink,max(d,z.y+.001),MILK,aa);
        }
    }
    ink*=1-smoothstep(.85,1,t);
    clip(ink.a-.013);
    half3 rgb=ink.rgb/max(ink.a,.001);
    #ifndef UNITY_COLORSPACE_GAMMA
    rgb=SRGBToLinear(rgb);
    #endif
    return half4(rgb,ink.a);
}
