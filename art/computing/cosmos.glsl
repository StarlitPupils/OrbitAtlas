// The accretion flow is art directed. The two reflected arcs are images
// of the far side of the disk, folded around the central shadow.
vec3 stars(vec2 p,float density,float scale,float speed) {
    vec2 uv=p*density;
    vec2 id=floor(uv);
    vec4 h=hash2(id+floor(density*38.));
    vec2 q=(fract(uv)-.26-.48*h.xy)/density;
    float l=length(q);
    float m=h.z*h.z*h.z;
    float tw=1.+.28*cos(speed*phase+h.y*92.);
    float rad=scale*(.00023+.00076*m);
    float pixels=max(rad,.55/res.y);
    float v=sq(rad/pixels)*bell(l/pixels);
    float rays=bell(q.y/pixels)*bell(q.x/(rad*14.))+bell(q.x/pixels)*bell(q.y/(rad*5.));
    v+=.084*bell(l/(rad*4.5))+.015*bell(l/(rad*15.))+.23*rays*pow(m,5.);
    return smoothstep(.88,1.,h.z)*.36*mix(vec3(.28,.56,1.),vec3(1.,.81,.58),h.w*h.w)*tw*v*(.26+4.*m);
}
vec3 clouds(vec2 p) {
    vec3 q=vec3(rot(-.52)*p,1.4);
    q.y+=.043*sin(q.x*8.)+.21;
    q.xy*=vec2(3.1,5.);
    q.z+=.058*sin(phase);
    q.x+=.047*cos(phase);
    float sculpt=fb(q+4.1,6);
    vec3 f=q+vec3(sculpt,-sculpt,.45)*2.44;
    float dust=fb(f,8);
    float ridge=sq(sat(1.-abs(dust-.46)*4.3));
    float field=fb(2.*f+3.7,6);
    vec3 color=mix(vec3(.015,.20,.46),vec3(.54,.17,.075),smoothstep(.28,.76,sculpt));
    vec3 glow=mix(vec3(.025,.43,.66),vec3(.24,.14,.49),smoothstep(-.4,.6,p.x));
    float weight=bell((q.y-1.44*sculpt+.7)*.60);
    vec3 col=.15*color*weight*(.23+ridge)*smoothstep(.36,.79,field);
    col+=glow*.22*smoothstep(.35,.75,dust)*weight;
    col+=.15*glow*pow(sculpt,3.)+.028*vec3(.12,.27,.57);
    col*=mix(.17,1.,smoothstep(.2,.61,field));
    // Diffuse filaments behind the far stars.
    float veil=fb(f*vec3(1.9,2.1,.91)+vec3(1.3,-1.7,4.),7);
    float streak=bell((veil-.56)/.114)*bell((dust-.64)/.144);
    col+=.102*mix(vec3(.036,.134,.61),vec3(.49,.095,.042),sculpt)*streak*weight;
    return col;
}
vec3 flow(float r,float a,float offset){
    float radial=r*11.;
    // Speed bands crossfade in the radial direction to close the loop.
    float w=phase+offset;
    float n=n2(vec2(radial,0.));
    float streak=n2(vec2(radial*3.1,11.));
    float curl=r*.82;
    vec3 q1=vec3(rot(a+2.*w+curl)[0]*2.3,r*8.8);
    vec3 q2=vec3(rot(a+w+curl)[0]*3.5,r*9.3);
    float knots=mix(fb(q1,5),fb(q2,4),smoothstep(1.5,3.8,r));
    float seed=noise3(vec3(rot(a+3.*w+curl)[0]*3.,r*32.));
    float mag=.15+4.*sq(knots)*(.24+.7*n+.58*seed+.75*streak);
    vec3 col=mix(vec3(1.,.17,.034),vec3(1.,.56,.21),smoothstep(.16,.83,knots));
    col=mix(col,vec3(.32,.53,.91),smoothstep(2.,5.2,r));
    return col*mag*mag*.224;
}
vec3 accretion(vec2 coord,vec3 sky){
    vec2 q=rot(-.152-.066*sin(phase))*(coord-centerBH)/radiusBH;
    float d=length(q),a=atan(q.y,q.x);
    float approach=.79-.44*q.x/max(1.,d);
    float sy=.159+.047*sin(phase+.6);
    vec3 col=sky*(.001+.999*smoothstep(.99,1.022,d));
    float thickness=.016+.02*sy;
    // Split the indirect image into tangent arcs, with a thinner lower echo.
    float side=abs(sin(a));
    float b=q.y>0.?1.32:.60;
    float u=(d-1.)/(.073+side*side*.28*b);
    float r=1.3+max(u-.09,0.)*1.13;
    float v=bell((u-.62)/.58)+.28*bell((u-.84)/1.4);
    if(d>=.988&&u<5.) {
        col+=flow(r,a,0.)*approach*v*(.68+.55*side)*b*smoothstep(-.03,.16,u);
        col+=vec3(1.,.56,.23)*approach*bell((u-.32)/.11)*1.7;
    }
    float lens=1.-.38*exp(-sq(q.x*.48));
    float dy=(q.y+.044*exp(-sq(q.x*.57)))/lens;
    float front=length(vec2(q.x,dy/sy));
    float back=length(vec2(q.x,dy/(sy*.63)));
    float R=mix(front,back,smoothstep(-.03,.07,dy));
    float span=smoothstep(1.36,1.94,R)*exp(-max(R-1.72,0.)*.86);
    if(R<12.){
        float phi=atan(dy/sy,q.x);
        float disc=span*(1.-smoothstep(-.05,.08,dy)*.65)*(1.-.82*smoothstep(0.,.36,dy));
        disc*=mix(1.,smoothstep(.93,1.4,abs(q.x)),smoothstep(.0,.24,dy));
        vec3 ca=flow(R,phi,.23);
        col=mix(col,ca*(.64+2.4*approach),sat(disc*1.7));
        col+=ca*approach*4.*bell((R-1.86)/.11)*(1.-smoothstep(-.05,.025,dy));
    }
    float ring=bell((d-1.)/thickness);
    col+=(vec3(1.,.75,.44)*ring*3.1+gold*.28*bell((d-1.014)/.086))*approach;
    col+=vec3(.98,.35,.10)*.031*bell((d-1.2)/.33);
    col+=vec3(.42,.15,.075)*.058*bell(d/2.9)*smoothstep(.9,1.16,d);
    float horizon=bell(q.y/.044)*bell(q.x/4.4)*smoothstep(.91,1.2,abs(q.x));
    col+=gold*horizon*(.15+.35*approach);
    col*=1.+(.065*sin(phase*3.)+.165*pulse)*bell(d/4.);
    return col;
}
// A band of star-forming regions. Several scales of dust extinguish the
// brighter blue and honey-coloured regions, leaving gaps between clusters.
vec2 galacticCenter(){
    return vec2(.396-.043*focus+.032*sin(phase),.201+.048*focus+.018*sin(phase));
}
vec3 beacon(vec2 q,vec3 hue,float rad,float level){
    float r=length(q)/rad;
    vec2 e=q/rad;
    float l=.38*bell(r/4.)+.073*bell(r/10.)+.015*bell(r/22.);
    float glint=bell(e.x*.78)*bell(e.y/7.)+bell(e.y*1.51)*bell(e.x/19.);
    return (hue*(l+.55*glint)+vec3(1.)*bell(r)*3.)*level;
}
vec3 milkyWay(vec2 p) {
    vec2 v=rot(-.403-.048*sin(phase))*(p-galacticCenter());
    vec2 q=v*vec2(1.75,6.3);
    float drift=.029*sin(phase);
    float angle=atan(q.y,q.x);
    float r=length(q);
    vec3 t=vec3(q.x*3.4,q.y*1.72,6.2+drift);
    float swirl=fb(t+1.7,6);
    float lane=fb(t*2.2+vec3(.32,-1.7,.45)*swirl,7);
    float fold=fb(t*5.7+lane*3.2,6);
    float d=bell((q.y+.33*(lane-.67)-.21*sin(v.x*6.3))/.58);
    float grit=fb(t*16.+2.3*swirl,5);
    float edge=bell(r/.86);
    float g=.47*edge+.68*d*bell(q.x/1.07);
    float dark=smoothstep(.34,.64,lane*.72+fold*.28);
    float plume=sat(1.49*fold-.112);
    float fog=(.23+1.8*plume)*(.28+.93*dark)*g;
    float w=sin(2.*angle+7.*r-.92*sin(phase)+2.4*lane);
    float f=(.56+.44*w)*bell(r/.73);
    vec3 color=mix(vec3(.12,.22,.76),vec3(.075,.47,.97),swirl);
    color=mix(color,vec3(.75,.48,.24),smoothstep(.00,.81,d*dark+f*.27));
    vec3 c=color*(.128*f+.169*fog)*(.13+.58*grit+.29*plume);
    c+=vec3(.16,.37,1.)*.10*bell(v.y/.21)*bell(v.x/.69)*swirl;
    float laneWidth=q.y+.079-.155*(lane-.6)-.17*(fold-.55);
    c*=1.-.74*bell(laneWidth/.144)*smoothstep(.28,.61,grit);
    c+=vec3(1.,.63,.27)*.46*bell(r/.213)*(.25+1.7*fold)*(.56+.52*w);
    vec2 parallax=p+vec2(.012*cos(phase),.014*sin(phase));
    vec3 micro=stars(parallax,253.,.41,2.)+stars(parallax+1.4,219.,.37,3.);
    micro+=stars(p+vec2(.023*cos(phase),.021*sin(phase)),135.,.63,1.)*.65;
    c+=mix(micro.bgr,micro.rgb,1.-edge*.77)*(fog+f)*(.21+grit)*.91*smoothstep(.185,.67,swirl*fold+.23);
    c*=.027+.973*smoothstep(-.099,.221,p.x);
    c+=beacon(v,vec3(1.,.72,.38),.0046,1.41+focus*.96);
    c+=beacon(v-vec2(.207,.049),mix(blue,white,.49),.00239,.93);
    c+=beacon(v-vec2(-.143,-.014),mix(gold,white,.46),.00183,.81);
    c+=beacon(v-vec2(-.038,.123),vec3(.47,.63,1.),.001267,.92);
    return c;
}
vec3 cosmos(vec2 p){
    vec2 dp=p-centerBH;
    vec2 view=p+vec2(cos(phase)*.027,sin(phase)*.016);
    float ratio=radiusBH/max(.072,length(dp));
    view-=dp*ratio*ratio*.76;
    vec3 col=.52*clouds(view);
    col+=stars(view,112.,.38,2.)*.33+stars(view,48.,.59,1.)*.38;
    col+=stars(view+5.6,16.,1.26,3.)*.22;
    col+=vec3(.025,.33,.54)*.069*bell(length((p+vec2(.24,-.14))*vec2(1.,1.16))/.54);
    vec3 base=col;
    col=accretion(p,col);
    col=mix(base,col,smoothstep(-.052,.29,p.x))*(.39+.61*smoothstep(-.27,.19,p.x));
    col*=.71;
    return col;
}

vec3 astrolabe(vec2 p) {
    vec2 center=vec2(-.403+.006*sin(phase),.005);
    vec2 q=p-center;
    float a=atan(q.y,q.x)/tau;
    float r=length(q);
    float v=a+phase/tau;
    float k=.345+.018*focus;
    float mask=smoothstep(-.32,.47,q.y+.09);
    float w=.00043;
    float m=stroke(r-k,w)*step(.09,fract(a*4.+.1));
    m+=stroke(r-k-.021,w*.78)*step(.34,fract(v*7.));
    m+=stroke(r-k-.024,w*.48)*step(.73,fract(v*7.));
    m+=stroke(r-k-.068,w*.5)*step(.53,fract((a-phase/tau)*5.));
    float len=tick(a,24.)<.0025?.014:.0035;
    m+=stroke(tick(a,168.)*r,w)*step(abs(r-k-.010),len)*step(.15,fract(a*4.+.015));
    m+=stroke(tick(v,7.)*r,w*.83)*step(abs(r-k-.026),.009);
    vec3 c=m*mix(vec3(.92,.42,.14),vec3(.56,.78,1.),.37)*.21*mask;
    c+=mix(gold,white,.42)*.48*stroke(r-k-.043,.00078)*bell(tick(v,7.)/.089)*mask;
    c+=beacon(q-(k+.021)*rot(.52+phase)[0],ice,.00156,.69)*mask;
    c+=beacon(q-(k+.021)*rot(3.1+phase)[0],gold,.0018,.71)*mask;
    return c;
}
// A graph is inferred from separate observations, traced outwards, then
// reflected as a travelling signal. Lines form only after the stars appear.
vec3 thoughts(vec2 p){
    vec3 c=vec3(0.);
    const vec2 anchors[12]=vec2[12](vec2(.095,-.048),vec2(.218,-.101),
        vec2(.354,.013),vec2(.47,.058),vec2(.598,.032),vec2(.675,.131),
        vec2(.777,.19),vec2(.254,.121),vec2(.31,-.227),vec2(.137,-.277),
        vec2(.024,-.227),vec2(.504,.295));
    const int origin[12]=int[12](0,0,1,2,3,4,5,2,1,8,9,5);
    if(p.x<-.13)return c;
    vec2 spots[12];
    for(int i=0;i<12;i++){
        float j=float(i);
        spots[i]=anchors[i]+.023*vec2(sin(phase+.57*j),cos(phase+.49*j));
    }
    float awake=.5-.5*cos(phase-.57);
    for(int i=0;i<12;i++){
        float j=float(i);
        vec2 q=p-spots[i];
        float light=.5+.5*cos(phase*2.-j*.64);
        float rad=i==2||i==5||i==9?.00266:.00161;
        float start=j*.058;
        float reveal=smoothstep(start,start+.3,awake);
        float brightness=.19+.68*reveal+.38*light;
        vec3 col=i==2||i==6?vec3(1.,.67,.29):vec3(.16,.57,1.);
        c+=beacon(q,col,rad,brightness);
        if(i==0)continue;
        vec2 tail=p-spots[origin[i]],delta=spots[i]-spots[origin[i]];
        float along=sat(dot(tail,delta)/dot(delta,delta));
        float d=length(tail-delta*along);
        float draw=smoothstep(-.001,.031,reveal-along+.001)*smoothstep(.01,.1,reveal);
        float lead=bell((along-reveal)/.059)*smoothstep(0.,.1,reveal)*(1.-smoothstep(.90,1.,reveal));
        float ray=stroke(d,.00040)*(.146+.71*lead)+bell(d/.00167)*(.016+.39*lead);
        c+=col*draw*ray;
        c+=col*stroke(length(q)-.014,.00037)*light*reveal*.31;
    }
    return c;
}
