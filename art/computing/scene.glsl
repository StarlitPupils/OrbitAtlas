// A few foreground motes in a wider aperture, out of the focus plane.
vec3 dust(vec2 p,int layer){
    float i=float(layer);
    vec2 q=p*(3.8+i*2.)+vec2(.21*cos(phase+i),phase/tau*5.-.26*sin(phase+i));
    vec2 id=floor(q);
    vec4 h=hash2(vec2(id.x+321.*i,mod(id.y,5.)));
    vec2 e=(fract(q)-.24-.52*h.xy)/(.7+h.z*.6);
    float depth=.2+.8*h.w;
    float l=length(e)/depth;
    float flare=bell(l/.012)+.072*bell(l/.045);
    float fade=sq(sin(phase*2.+h.y*35.));
    return mix(gold,blue,h.x)*fade*mix(flare, .033*smoothstep(.002,.014,.058-l)*bell(l/.032),float(layer==0))*.62;
}
// Luminous trails bend around the head. Bits are indexed by distance
// along each channel so the same packet re-enters on the loop boundary.
vec3 packets(vec2 p){
    vec3 c=vec3(0.);
    if(p.x>-.27)return c;
    float k=focus*.35;
    float u=p.x+.61;
    float gate=1.-smoothstep(-.688,-.32,p.x);
    for(int j=0;j<39;j++){
        float i=float(j);
        vec4 h=hash2(vec2(i+31.,174.));
        float y=(h.x-.47)*.82;
        float d=p.y-.048-y-.26*u*u*(h.z-.28)-u*(y*.93+.12+k*.6);
        d-=.026*sin(phase+19.*h.w+2.*u);
        if(abs(d)>.024)continue;
        float travel=(2.+floor(h.w*3.))*phase/tau;
        float f=fract(h.y+.98*u-travel);
        float tail=smoothstep(.57,.997,f);
        vec3 ink=mix(blue,ice,h.y);
        float strength=gate*(.11+.89*h.z)*(.19+.81*tail)*(.41+.36*focus);
        float mask=(1.-smoothstep(-.037,.164,u-.035*h.x));
        c+=strength*ink*mask*(stroke(d,.00029)*.52+bell(d/.0024)*.118);
        float spark=bell((f-.97)/.008);
        c+=strength*ink*(1.48*stroke(d,.00073)+.41*bell(d/.005))*spark;
        if(j%3==0){
            vec2 q=vec2(f*75.,d*77.);
            float code=step(.496,hash2(vec2(i,floor(q.x))).x);
            vec2 xy=vec2(fract(q.x)-.5,q.y-.64);
            float zero=bell((length(xy*vec2(1.,.61))-.192)/.057);
            float one=bell(xy.x/.042)*step(abs(xy.y),.28);
            c+=ink*mix(zero,one,code)*mask*strength*1.05;
        }else{
            vec2 q=vec2(f*132.,d*350.);
            float led=step(.66,hash2(vec2(i,floor(q.x))).y);
            c+=ink*strength*led*step(.19,fract(q.x))*stroke(d,.00084);
        }
    }
    return c;
}
vec2 project(vec3 p) {
    p.xz=rot(yaw)*p.xz;
    p.y+=.31;
    p.xy=rot(tilt)*p.xy;
    p.y-=.31;
    return offset+fov*p.xy/(1.-p.z/7.8);
}
vec3 glassLight(vec2 p){
    vec2 eye=project(vec3(.873,-.072,.32));
    vec2 te=project(vec3(-.243,-.167,.94));
    vec2 q=p-eye;
    float glare=(.34+.38*pulse+.31*focus)*(1.-.91*bell((cos(phase-.75)-1.)/.0041));
    float slit=.67*bell(q.y/.00083)*bell(q.x/.207)+.11*bell(q.y/.0038)*bell(q.x/.168);
    float orb=.45*bell(length(q)/.022)+.10*bell(length(q)/.068);
    vec3 c=glare*ice*(slit+orb);
    c+=blue*(.37*bell((p.y-te.y)/.00062)*bell((p.x-te.x)/.17)+.172*bell(length(p-te)/.047));
    return c;
}
// The head's internal model echoes the same observations at a smaller
// scale a beat after the stars have been connected in the sky.
vec3 echo(vec2 p){
    if(p.x>-.16)return vec3(0.);
    const vec2 nodes[8]=vec2[8](vec2(-.713,.273),vec2(-.43,.447),
        vec2(-.176,.322),vec2(.063,.587),vec2(.275,.712),vec2(.57,.52),
        vec2(.412,.26),vec2(-.091,.78));
    const int parent[8]=int[8](0,0,1,2,3,4,5,3);
    vec2 spots[8];
    vec3 c=vec3(0.);
    float thought=.5-.5*cos(phase-1.17);
    for(int i=0;i<8;i++){
        vec2 u=nodes[i];
        float z=.846*sqrt(sat(1.-dot(u-vec2(-.09,.10),u-vec2(-.09,.10))));
        spots[i]=project(vec3(u,z));
        float k=float(i);
        vec2 delta=spots[i]-spots[parent[i]];
        vec2 tail=p-spots[parent[i]];
        float onset=.23+.069*k;
        float show=smoothstep(onset,onset+.218,thought);
        float t=sat(dot(tail,delta)/max(.00001,dot(delta,delta)));
        float ds=length(tail-delta*t);
        vec3 ink=mix(ice,vec3(1.,.56,.22),.87);
        c+=ink*stroke(ds,.00039)*smoothstep(.0,.024,show-t)*.54;
        c+=beacon(p-spots[i],ink,.00178,show*.85);
        c+=beacon(tail-delta*show,ice,.001,show*(1.-show)*6.);
    }
    return c;
}
vec3 fibers(vec2 p){
    float u=-p.y-.19;
    if(u<0.||p.x>.065)return vec3(0.);
    vec3 c=vec3(0.);
    for(int i=0;i<31;i++){
        float k=float(i);
        vec4 h=hash2(vec2(k,173.));
        float dir=i%2==0?1.:-1.;
        float f=.066+.048*h.x+(.21+3.32*h.y)*u*u+.014*sin(phase+u*7.+k);
        float ray=.5+.5*sin(phase*4.+k*1.84+u*26.);
        float d=(p.x+.389+.14*u-dir*f);
        float w=smoothstep(.014,.15,u)*(.14+.71*sq(h.w));
        float line=stroke(d,.00036)*.31+.044*bell(d/.002);
        c+=mix(blue,ice,h.w)*w*(line*(.25+.75*ray)+.93*pow(ray,71.)*bell(d/.00089));
    }
    return c;
}
uniform vec2 jitter;
uniform float sampleWeight;
void main(){
    vec2 p=(vec2(gl_FragCoord.x,res.y-gl_FragCoord.y)+jitter-.5*res)/res.y;
    pulse=pow(.5+.5*cos(2.*phase+.5),6.);
    focus=.5-.5*cos(phase);
    centerBH=vec2(.64-.046*focus+.015*sin(phase),-.16+.023*sin(phase+.64));
    radiusBH=.026+.002*focus;
    vec3 col=cosmos(p)+milkyWay(p)+astrolabe(p);
#ifndef ATLAS_BACKGROUND
    col+=thoughts(p);
#endif
    col=android(p,col);
    col+=packets(p)+glassLight(p)+fibers(p);
#ifndef ATLAS_BACKGROUND
    col+=echo(p);
#endif
    for(int i=0;i<3;++i)col+=dust(p,i);
    frag=vec4(clamp(col,0.,12.)*sampleWeight,1.);
}
